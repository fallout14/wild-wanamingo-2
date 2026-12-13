// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/Warps/AutoWarperSystem.cs
// Changed for Wild Wanamingo: WW2 has no Misfits WarperSystem, so the move (pulls, velocity) lives here.
using System.Linq;
using System.Numerics;
using Content.Shared._Misfits.Warps;
using Content.Shared.Ghost.Components;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.StepTrigger.Systems;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Server._Misfits.Warps;

/// <summary>
/// Mapper-placed walk-over warp points. Stepping on F14WarperPointAtoB fades the screen and moves the player to an
/// F14WarperPointBtoA, wherever it is (other maps included); the same works for any other letter pair.
/// </summary>
public sealed partial class AutoWarperSystem : EntitySystem
{
    private static readonly TimeSpan ReturnDelay = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan TravelDuration = TimeSpan.FromSeconds(2.5);
    private static readonly TimeSpan FadeOutDuration = TimeSpan.FromSeconds(0.25);

    /// <summary>
    /// Prototype prefix every endpoint shares; the rest of the ID is the letter pair.
    /// </summary>
    private const string EndpointPrefix = "F14WarperPoint";

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedMapSystem _maps = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private PullingSystem _pulling = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    private readonly Dictionary<EntityUid, (EntityUid Destination, TimeSpan Due)> _pendingWarps = new();

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<AutoWarperComponent, StepTriggerAttemptEvent>(OnStepTriggerAttempt);
        SubscribeLocalEvent<AutoWarperComponent, StepTriggeredOnEvent>(OnSteppedOnto);
    }

    /// <inheritdoc/>
    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        foreach (var (traveller, pending) in _pendingWarps.ToArray())
        {
            if (now < pending.Due)
                continue;

            _pendingWarps.Remove(traveller);
            if (Deleted(traveller))
                continue;

            var sourceMap = Transform(traveller).MapID;
            if (Deleted(pending.Destination) || !WarpEntityTo(traveller, pending.Destination))
            {
                RemComp<AutoWarperCooldownComponent>(traveller);
                continue;
            }

            if (TryComp<AutoWarperCooldownComponent>(traveller, out var arrivalGuard))
                arrivalGuard.HasArrived = true;

            if (sourceMap != Transform(pending.Destination).MapID &&
                TryComp<ActorComponent>(traveller, out var actor) &&
                GetDestinationName(pending.Destination) is { } placeName)
            {
                RaiseNetworkEvent(new AutoWarperArrivalEvent(placeName), actor.PlayerSession.Channel);
            }
        }

        var guardQuery = EntityQueryEnumerator<AutoWarperCooldownComponent>();
        while (guardQuery.MoveNext(out var traveller, out var guard))
        {
            if (guard.HasArrived && !guard.HasLeftDestination)
                guard.HasLeftDestination = IsOutsideArrivalLine(traveller, guard.ArrivalPrototypeId);
        }
    }

    private void OnStepTriggerAttempt(Entity<AutoWarperComponent> ent, ref StepTriggerAttemptEvent args)
    {
        if (!HasComp<ActorComponent>(args.Tripper))
        {
            args.Cancelled = true;
            return;
        }

        args.Continue = true;
    }

    private void OnSteppedOnto(Entity<AutoWarperComponent> ent, ref StepTriggeredOnEvent args)
    {
        // These endpoints are for player traversal, not loose items or NPCs.
        if (!TryComp<ActorComponent>(args.Tripper, out var actor) ||
            (TryComp<AutoWarperCooldownComponent>(args.Tripper, out var cooldown) &&
             (cooldown.ExpiresAt > _timing.CurTime || !cooldown.HasLeftDestination)))
        {
            return;
        }

        var sourcePrototypeId = MetaData(ent.Owner).EntityPrototype?.ID;
        var destinationPrototypeId = sourcePrototypeId == null ? null : GetOppositePrototypeId(sourcePrototypeId);
        if (destinationPrototypeId == null)
            return;

        var destination = FindOppositeEndpoint(ent.Owner, destinationPrototypeId);
        if (destination == null || !PrepareDestinationMap(destination.Value))
            return;

        var arrivalGuard = EnsureComp<AutoWarperCooldownComponent>(args.Tripper);
        arrivalGuard.ExpiresAt = _timing.CurTime + TravelDuration + ReturnDelay;
        arrivalGuard.ArrivalPrototypeId = destinationPrototypeId;
        arrivalGuard.HasArrived = false;
        arrivalGuard.HasLeftDestination = false;
        _pendingWarps[args.Tripper] = (destination.Value, _timing.CurTime + TravelDuration);
        // The final quarter second occurs after the server moves the traveller, so the player
        // fades back in only once they have reached the other endpoint.
        RaiseNetworkEvent(new AutoWarperTravelEvent((float) (TravelDuration + FadeOutDuration).TotalSeconds), actor.PlayerSession.Channel);
    }

    /// <summary>
    /// The endpoint name defines its opposite. For example, AtoB can only resolve BtoA.
    /// This also works for additional letter pairs without changing the system.
    /// </summary>
    private static string? GetOppositePrototypeId(string sourcePrototypeId)
    {
        const string prefix = EndpointPrefix;
        if (!sourcePrototypeId.StartsWith(prefix, StringComparison.Ordinal))
            return null;

        var pair = sourcePrototypeId[prefix.Length..];
        var separator = pair.IndexOf("to", StringComparison.Ordinal);
        if (separator <= 0 || separator + 2 >= pair.Length ||
            pair.IndexOf("to", separator + 2, StringComparison.Ordinal) >= 0)
        {
            return null;
        }

        return $"{prefix}{pair[(separator + 2)..]}to{pair[..separator]}";
    }

    /// <summary>
    /// Only an entity of the opposite endpoint prototype is a valid destination. Prefer a
    /// running map over a map loaded for staging; the latter can be initialized on use.
    /// </summary>
    private EntityUid? FindOppositeEndpoint(EntityUid source, string destinationPrototypeId)
    {
        EntityUid? loadedEndpoint = null;
        // loadmap pauses every endpoint until its map is initialized. The regular entity query
        // excludes paused entities, so it would never find a marker on the loaded map.
        var query = AllEntityQuery<AutoWarperComponent, MetaDataComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var meta, out var xform))
        {
            if (uid == source || Deleted(uid) || meta.EntityPrototype?.ID != destinationPrototypeId ||
                !_maps.MapExists(xform.MapID))
                continue;

            if (_maps.IsInitialized(xform.MapID))
            {
                if (_maps.IsPaused(xform.MapID))
                    continue;

                return uid;
            }

            loadedEndpoint ??= uid;
        }

        return loadedEndpoint;
    }

    /// <summary>
    /// The loadmap console command leaves newly loaded maps uninitialized and paused. Start only
    /// the selected destination map, so the player can be moved there after the fade.
    /// An initialized map that an admin deliberately paused remains unavailable.
    /// </summary>
    private bool PrepareDestinationMap(EntityUid destination)
    {
        var mapId = Transform(destination).MapID;
        if (!_maps.MapExists(mapId))
            return false;

        if (!_maps.IsInitialized(mapId))
            _maps.InitializeMap(mapId);

        return !_maps.IsPaused(mapId);
    }

    /// <summary>Prefer the destination grid's mapper-provided name, then its map name.</summary>
    private string? GetDestinationName(EntityUid destination)
    {
        var xform = Transform(destination);
        if (xform.MapUid is { } destinationMap && HasComp<AutoWarperSuppressWelcomeComponent>(destinationMap))
            return null;

        if (xform.GridUid is { } grid && IsPlaceName(Name(grid)))
            return Name(grid);

        if (xform.MapUid is { } map && IsPlaceName(Name(map)))
            return Name(map);

        return null;
    }

    private static bool IsPlaceName(string name) =>
        !string.IsNullOrWhiteSpace(name) &&
        !name.Equals("grid", StringComparison.OrdinalIgnoreCase) &&
        !name.Equals("Map Entity", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A row of arrival markers is one exit area. Leaving one marker while still touching another
    /// must not arm an immediate return trip.
    /// </summary>
    private bool IsOutsideArrivalLine(EntityUid traveller, string arrivalPrototypeId)
    {
        var travellerXform = Transform(traveller);
        var travellerBounds = _lookup.GetWorldAABB(traveller, travellerXform);
        var query = EntityQueryEnumerator<AutoWarperComponent, MetaDataComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var meta, out var xform))
        {
            if (meta.EntityPrototype?.ID == arrivalPrototypeId &&
                xform.MapID == travellerXform.MapID &&
                _lookup.GetWorldAABB(uid, xform).Intersects(travellerBounds))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Moves a player onto the destination, bringing whatever they pull and stopping them
    /// from sliding on arrival.
    /// </summary>
    /// <returns>False when the destination's map is not running and the player is not a ghost.</returns>
    private bool WarpEntityTo(EntityUid user, EntityUid destination)
    {
        if (!TryComp(destination, out TransformComponent? destXform))
            return false;

        var destMap = destXform.MapID;
        if ((!_maps.MapExists(destMap) || !_maps.IsInitialized(destMap) || _maps.IsPaused(destMap))
            && !HasComp<GhostComponent>(user))
        {
            return false;
        }

        var warpEntity = user;

        if (TryComp(warpEntity, out PullerComponent? puller) && puller.Pulling is { } pulled)
        {
            _transform.SetCoordinates(pulled, destXform.Coordinates);
            _transform.AttachToGridOrMap(pulled);
            _transform.SetCoordinates(warpEntity, destXform.Coordinates);
            _transform.AttachToGridOrMap(warpEntity);
            _pulling.TryStartPull(warpEntity, pulled);
        }
        else
        {
            _transform.SetCoordinates(warpEntity, destXform.Coordinates);
            _transform.AttachToGridOrMap(warpEntity);
        }

        if (HasComp<PhysicsComponent>(warpEntity))
            _physics.SetLinearVelocity(warpEntity, Vector2.Zero);

        return true;
    }
}
