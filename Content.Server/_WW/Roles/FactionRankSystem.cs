// Rebuilt from fallout14-template's FactionRankSystem (https://github.com/fallout14/fallout14-template):
// Content.Server/_Misfits/FactionRank/FactionRankSystem.cs. WW2 keeps its NCR pin progressions and rank titles; this
// adds chat prefixes, ranks on the ID for pinless factions, one-at-a-time pins, and ranks leadership sets.
using System.Linq;
using System.Threading.Tasks;
using Content.Server._Misfits.RankTitle;
using Content.Server.Access.Systems;
using Content.Server.Database;
using Content.Server.VoiceMask;
using Content.Shared._Misfits.NCRRankPin;
using Content.Shared._Misfits.RankTitle;
using Content.Shared._WW.Roles;
using Content.Shared.Chat;
using Content.Shared.GameTicking;
using Content.Shared.Inventory;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Roles;
using Robust.Server.Player;
using Robust.Shared.Enums;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._WW.Roles;

/// <summary>
/// Faction ranks: the worn pin's prefix (or the ID's job rank) goes in front of a player's name when they talk as
/// themselves, so "SGT Jane Doe" on the radio. Pins with a <see cref="RankTitleComponent.Max"/> are held by that many
/// living players at most. Leadership can grant a rank above what playtime earned, or cap someone below it; both
/// are saved per player and pin progression.
/// </summary>
public sealed partial class FactionRankSystem : EntitySystem
{
    [Dependency] private IServerDbManager _db = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IdCardSystem _idCard = default!;
    [Dependency] private RankTitleSystem _rankTitle = default!;
    [Dependency] private MobStateSystem _mobState = default!;

    private readonly Dictionary<NetUserId, Dictionary<string, FactionRankOverride>> _overrides = new();

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawnComplete);
        SubscribeLocalEvent<ActorComponent, TransformSpeakerNameEvent>(OnTransformSpeakerName,
            after: new[] { typeof(InventorySystem), typeof(VoiceMaskSystem) });
        _players.PlayerStatusChanged += OnPlayerStatusChanged;
    }

    /// <inheritdoc/>
    public override void Shutdown()
    {
        base.Shutdown();
        _players.PlayerStatusChanged -= OnPlayerStatusChanged;
    }

    private void OnPlayerStatusChanged(object? sender, SessionStatusEventArgs args)
    {
        if (args.NewStatus == SessionStatus.Connected)
        {
            _ = LoadOverrides(args.Session.UserId);
            _ = LoadPicks(args.Session.UserId);
        }
        else if (args.NewStatus == SessionStatus.Disconnected)
        {
            _overrides.Remove(args.Session.UserId);
            _picks.Remove(args.Session.UserId);
        }
    }

    private async Task LoadOverrides(NetUserId user)
    {
        var rows = await _db.GetFactionRankOverridesAsync(user.UserId);
        _overrides[user] = rows.ToDictionary(r => r.Progression);
    }

    /// <summary>
    /// The rank leadership set for a player on a pin progression, if any.
    /// </summary>
    public FactionRankOverride? GetOverride(NetUserId user, string progression)
    {
        return _overrides.GetValueOrDefault(user)?.GetValueOrDefault(progression);
    }

    /// <summary>
    /// Saves a rank leadership set (a null pin clears it). Takes effect from the player's next spawn.
    /// </summary>
    public void SetOverride(NetUserId user, string progression, EntProtoId? pin, bool isCap, string setBy)
    {
        var cache = _overrides.GetValueOrDefault(user);
        if (pin is not { } pinId)
        {
            cache?.Remove(progression);
        }
        else if (cache != null)
        {
            cache[progression] = new FactionRankOverride
            {
                PlayerId = user.UserId, Progression = progression, Pin = pinId.Id, IsCap = isCap, SetBy = setBy,
                SetAt = DateTime.UtcNow,
            };
        }

        _ = _db.SetFactionRankOverrideAsync(user.UserId, progression, pin?.Id, isCap, setBy);

        // A promotion moves the player's own picks up with it, or they would spawn back in the lower rank.
        if (pin is { } granted && !isCap)
            RaisePicks(user, progression, granted);
    }

    /// <summary>
    /// The highest threshold a player may wear: what playtime earned, raised to leadership's grant or lowered to its cap.
    /// </summary>
    /// <param name="progression">The job's pin progression.</param>
    /// <param name="user">The player.</param>
    /// <param name="earned">Index of the highest threshold their playtime reaches, or -1.</param>
    public int GetHighest(NCRRankPinProgressionPrototype progression, NetUserId user, int earned)
    {
        if (GetOverride(user, progression.ID) is not { } set)
            return earned;

        var setIndex = progression.Thresholds.FindIndex(t => t.Entity.Id == set.Pin);
        if (setIndex < 0)
            return earned;

        return set.IsCap ? Math.Min(earned, setIndex) : Math.Max(earned, setIndex);
    }

    /// <summary>
    /// Which threshold of a progression a player wears: their pick for that character, or the highest they may wear
    /// without one, lowered past any pin that already has its <see cref="RankTitleComponent.Max"/> wearers.
    /// </summary>
    /// <param name="progression">The job's pin progression.</param>
    /// <param name="user">The player.</param>
    /// <param name="earned">Index of the highest threshold their playtime reaches, or -1.</param>
    /// <param name="slot">The character slot they spawn with, or null to ignore their pick.</param>
    /// <param name="full">The pin they were held back from because it was full, if any.</param>
    public int PickThreshold(NCRRankPinProgressionPrototype progression, NetUserId user, int earned, int? slot, out EntProtoId? full)
    {
        full = null;
        var index = GetHeld(progression, user, slot, GetHighest(progression, user, earned));
        while (index >= 0)
        {
            var pin = progression.Thresholds[index].Entity;
            if (!IsFull(pin))
                break;

            full ??= pin;
            index--;
        }

        return index;
    }

    /// <summary>
    /// Whether a pin already has as many living wearers as it allows.
    /// </summary>
    public bool IsFull(EntProtoId pin)
    {
        if (!_proto.TryIndex(pin, out var proto)
            || !proto.TryGetComponent<RankTitleComponent>(out var rank, EntityManager.ComponentFactory)
            || rank.Max <= 0)
        {
            return false;
        }

        var count = 0;
        var query = EntityQueryEnumerator<RankTitleComponent, MetaDataComponent>();
        while (query.MoveNext(out var uid, out _, out var meta))
        {
            if (meta.EntityPrototype?.ID == pin.Id && HolderIsAlive(uid))
                count++;
        }

        return count >= rank.Max;
    }

    private bool HolderIsAlive(EntityUid item)
    {
        var parent = Transform(item).ParentUid;
        while (parent.IsValid())
        {
            if (TryComp<MobStateComponent>(parent, out var mob))
                return !_mobState.IsDead(parent, mob);

            parent = Transform(parent).ParentUid;
        }

        return false;
    }

    private void OnPlayerSpawnComplete(PlayerSpawnCompleteEvent args)
    {
        if (args.JobId is not { } job)
            return;

        foreach (var ranks in _proto.EnumeratePrototypes<FactionJobRanksPrototype>())
        {
            if (!ranks.Ranks.TryGetValue(new ProtoId<JobPrototype>(job), out var rank))
                continue;

            StampRank(args.Mob, rank.Name, rank.Prefix);
            return;
        }
    }

    /// <summary>
    /// Puts a rank on the ID a mob carries, replacing any rank already on it. Does nothing without an ID.
    /// </summary>
    /// <param name="mob">Who carries the ID.</param>
    /// <param name="name">The rank's name.</param>
    /// <param name="prefix">Short form put in front of the carrier's name in chat and radio.</param>
    public void StampRank(EntityUid mob, string name, string prefix)
    {
        if (!_idCard.TryFindIdCard(mob, out var id))
            return;

        var stamp = EnsureComp<FactionRankIdComponent>(id);
        stamp.Name = name;
        stamp.Prefix = prefix;
    }

    private void OnTransformSpeakerName(Entity<ActorComponent> ent, ref TransformSpeakerNameEvent args)
    {
        // Only when they talk as themselves: masked, disguised or voice-changed speakers keep the name they show.
        if (args.VoiceName != Name(ent))
            return;

        string? prefix = null;
        if (_rankTitle.TryGetRankPin(ent, out var pin) && TryComp<RankTitleComponent>(pin, out var rank))
            prefix = rank.Prefix;

        if (string.IsNullOrEmpty(prefix) && _idCard.TryFindIdCard(ent, out var id)
            && TryComp<FactionRankIdComponent>(id, out var stamp))
        {
            prefix = stamp.Prefix;
        }

        if (!string.IsNullOrEmpty(prefix))
            args.VoiceName = $"{prefix} {args.VoiceName}";
    }
}
