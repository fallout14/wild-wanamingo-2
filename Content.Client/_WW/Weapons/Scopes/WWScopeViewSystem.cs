using Content.Client.Movement.Components;
using Content.Client.Movement.Systems;
using Content.Shared._WW.Weapons.Scopes;
using Content.Shared.Camera;
using Content.Shared.Hands;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Client.Player;

namespace Content.Client._WW.Weapons.Scopes;

/// <summary>
/// Moves the view toward the cursor while a scoped gun is wielded, using Wizden's binocular/Hristov cursor offset
/// with the reach set by the scope's magnification.
/// </summary>
public sealed partial class WWScopeViewSystem : EntitySystem
{
    [Dependency] private EyeCursorOffsetSystem _eyeOffset = default!;
    [Dependency] private WWScopeSystem _scope = default!;
    [Dependency] private IPlayerManager _player = default!;

    // Per-gun pan state (current/target position), so the view eases toward the cursor instead of jumping.
    private readonly Dictionary<EntityUid, EyeCursorOffsetComponent> _pan = new();

    /// <summary>
    /// The mouse wheel turned over the game view (MainViewport). With a variable-scoped gun in hand, wheel up zooms
    /// in and wheel down zooms out; returns false otherwise so the wheel does what it did before.
    /// </summary>
    public bool TryZoomWithWheel(float delta)
    {
        if (delta == 0 ||
            _player.LocalEntity is not { } user ||
            !_scope.TryGetHeldScope(user, out var scope) ||
            scope.Value.Comp.Magnifications.Count < 2)
        {
            return false;
        }

        RaiseNetworkEvent(new WWScopeZoomStepEvent(delta > 0 ? 1 : -1));
        return true;
    }

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<GunComponent, HeldRelayedEvent<GetEyeOffsetRelayedEvent>>(OnGetEyeOffset);
        SubscribeLocalEvent<GunComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnGetEyeOffset(Entity<GunComponent> ent, ref HeldRelayedEvent<GetEyeOffsetRelayedEvent> args)
    {
        if (!_scope.TryGetActiveScope(ent, out var scope))
        {
            _pan.Remove(ent);
            return;
        }

        if (!_pan.TryGetValue(ent, out var pan))
            _pan[ent] = pan = new EyeCursorOffsetComponent();
        pan.MaxOffset = scope.Value.Comp.MaxOffset;

        if (_eyeOffset.OffsetAfterMouse(ent, pan) is { } offset)
            args.Args.Offset += offset;
    }

    private void OnShutdown(Entity<GunComponent> ent, ref ComponentShutdown args)
    {
        _pan.Remove(ent);
    }
}
