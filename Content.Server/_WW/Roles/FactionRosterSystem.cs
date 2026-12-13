// Rebuilt from fallout14-template's FactionRosterSystem (https://github.com/fallout14/fallout14-template):
// Content.Server/_Misfits/FactionRoster/FactionRosterSystem.cs. One rank ladder per faction; the oath, recruit offer
// window, specialties and multiple tracks are left out.
using System.Linq;
using Content.Server._Misfits.RankTitle;
using Content.Server.Administration.Logs;
using Content.Server.Database;
using Content.Server.EUI;
using Content.Server.Players.JobWhitelist;
using Content.Shared._Misfits.NCRRankPin;
using Content.Shared._Misfits.RankTitle;
using Content.Shared._WW.Roles;
using Content.Shared.Actions;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Mobs.Systems;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using Robust.Server.Player;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._WW.Roles;

/// <summary>
/// Faction rosters: faction leadership sees who is in their faction (whitelisted, or on duty this round), hands out
/// or takes back the whitelisted jobs below their own, recruits nearby players onto the lowest one, and, for pin
/// factions, moves a member's rank pin. Rank changes write the job whitelist like the admin panel; pin changes are
/// saved by <see cref="FactionRankSystem"/>.
/// </summary>
public sealed partial class FactionRosterSystem : EntitySystem
{
    private static readonly EntProtoId OpenAction = "F14ActionOpenFactionRoster";

    [Dependency] private IAdminLogManager _adminLog = default!;
    [Dependency] private IServerDbManager _db = default!;
    [Dependency] private EuiManager _eui = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private JobWhitelistManager _whitelist = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private FactionRankSystem _factionRank = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedJobSystem _job = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private RankTitleSystem _rankTitle = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private readonly Dictionary<string, Dictionary<NetUserId, RosterRecord>> _cache = new();
    private readonly HashSet<string> _loading = new();
    private readonly List<FactionRosterEui> _openUis = new();

    private sealed record RosterRecord(string Name, HashSet<string> Held);

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<FactionRosterComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<FactionRosterComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<FactionRosterComponent, OpenFactionRosterActionEvent>(OnOpen);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _cache.Clear());
    }

    private void OnMapInit(Entity<FactionRosterComponent> ent, ref MapInitEvent args)
    {
        _actions.AddAction(ent, ref ent.Comp.Action, OpenAction);
    }

    private void OnShutdown(Entity<FactionRosterComponent> ent, ref ComponentShutdown args)
    {
        _actions.RemoveAction(ent.Owner, ent.Comp.Action);
    }

    private void OnOpen(Entity<FactionRosterComponent> ent, ref OpenFactionRosterActionEvent args)
    {
        if (!_proto.TryIndex(ent.Comp.Roster, out var roster)
            || !TryComp<ActorComponent>(ent, out var actor)
            || !IsAuthorized(ent, roster))
        {
            return;
        }

        args.Handled = true;
        foreach (var open in _openUis.Where(u => u.Player == actor.PlayerSession).ToList())
        {
            open.Close();
        }

        _eui.OpenEui(new FactionRosterEui(this, roster, ent), actor.PlayerSession);
        if (!_cache.ContainsKey(roster.ID))
            LoadRoster(roster);
    }

    /// <summary>
    /// Whether someone may use a roster: they carry it, are alive and awake, and hold a job that can change
    /// something on it.
    /// </summary>
    public bool IsAuthorized(EntityUid user, FactionRosterPrototype roster)
    {
        if (!TryComp<FactionRosterComponent>(user, out var comp) || comp.Roster != roster.ID
            || !_mobState.IsAlive(user))
        {
            return false;
        }

        var job = GetJob(user);
        return RankLimit(roster, job) > 0 || job is { } j && roster.PinManagers.Contains(j);
    }

    /// <summary>
    /// Adds a roster window to the ones refreshed on changes.
    /// </summary>
    public void RegisterUi(FactionRosterEui ui) => _openUis.Add(ui);

    /// <summary>
    /// Removes a closed roster window.
    /// </summary>
    public void UnregisterUi(FactionRosterEui ui) => _openUis.Remove(ui);

    /// <summary>
    /// Reloads who holds the roster's ranks from the database.
    /// </summary>
    public async void LoadRoster(FactionRosterPrototype roster)
    {
        if (!_loading.Add(roster.ID))
            return;

        DirtyUis(roster.ID);
        try
        {
            var rows = await _db.GetJobWhitelistHoldersAsync(roster.Ranks.Select(r => r.Id).ToList());
            var records = new Dictionary<NetUserId, RosterRecord>();
            foreach (var (player, name, job) in rows)
            {
                var user = new NetUserId(player);
                if (!records.TryGetValue(user, out var record))
                    records[user] = record = new RosterRecord(name, new HashSet<string>());

                record.Held.Add(job);
            }

            _cache[roster.ID] = records;
        }
        finally
        {
            _loading.Remove(roster.ID);
            DirtyUis(roster.ID);
        }
    }

    private void DirtyUis(string roster)
    {
        foreach (var ui in _openUis)
        {
            if (ui.Roster.ID == roster)
                ui.StateDirty();
        }
    }

    private ProtoId<JobPrototype>? GetJob(EntityUid body)
    {
        return _mind.TryGetMind(body, out var mind, out _) && _job.MindTryGetJobId(mind, out var job) ? job : null;
    }

    /// <summary>
    /// How many of the roster's ranks, from the bottom, a job may manage.
    /// </summary>
    private static int RankLimit(FactionRosterPrototype roster, ProtoId<JobPrototype>? job)
    {
        if (job is not { } j)
            return 0;

        if (roster.Command.Contains(j))
            return roster.Ranks.Count;

        return Math.Max(0, roster.Ranks.IndexOf(j));
    }

    private bool Holds(FactionRosterPrototype roster, NetUserId user, ProtoId<JobPrototype> rank)
    {
        if (_players.TryGetSessionById(user, out _))
            return _whitelist.IsWhitelisted(user, rank);

        return _cache.GetValueOrDefault(roster.ID)?.GetValueOrDefault(user)?.Held.Contains(rank.Id) == true;
    }

    /// <summary>
    /// Whether the viewer may change this member's ranks at all: never themselves, never command, and never someone
    /// holding a rank at or above the viewer's reach.
    /// </summary>
    private bool InReach(FactionRosterPrototype roster, EntityUid viewer, NetUserId target, int limit)
    {
        if (TryComp<ActorComponent>(viewer, out var actor) && actor.PlayerSession.UserId == target)
            return false;

        if (Body(target) is { } body && GetJob(body) is { } job && roster.Command.Contains(job))
            return false;

        for (var i = limit; i < roster.Ranks.Count; i++)
        {
            if (Holds(roster, target, roster.Ranks[i]))
                return false;
        }

        return true;
    }

    private EntityUid? Body(NetUserId user)
    {
        return _players.TryGetSessionById(user, out var session) ? session.AttachedEntity : null;
    }

    /// <summary>
    /// The window's contents for one leader.
    /// </summary>
    public FactionRosterEuiState BuildState(FactionRosterEui ui)
    {
        var roster = ui.Roster;
        var viewerJob = GetJob(ui.Viewer);
        var limit = RankLimit(roster, viewerJob);
        var pinManager = viewerJob is { } vj && roster.PinManagers.Contains(vj);
        var departmentJobs = _proto.Index(roster.Department).Roles.ToHashSet();

        var rows = new Dictionary<NetUserId, string>();
        foreach (var (user, record) in _cache.GetValueOrDefault(roster.ID) ?? new())
        {
            rows[user] = record.Name;
        }

        foreach (var session in _players.Sessions)
        {
            if (session.AttachedEntity is { } body && GetJob(body) is { } job && departmentJobs.Contains(job))
                rows[session.UserId] = Name(body);
        }

        var members = new List<FactionRosterMember>();
        foreach (var (user, name) in rows.OrderBy(r => r.Value))
        {
            var body = Body(user);
            var job = body is { } b ? GetJob(b) : null;
            string? onDuty = job is { } dj && departmentJobs.Contains(dj) && _proto.TryIndex(dj, out var jp)
                ? jp.LocalizedName
                : null;

            var reach = InReach(roster, ui.Viewer, user, limit);
            var held = roster.Ranks.Select(r => Holds(roster, user, r)).ToList();
            var canChange = roster.Ranks.Select((_, i) => reach && i < limit).ToList();

            string? pinTitle = null;
            bool up = false, down = false;
            if (TryGetPinStep(body, job, out var progression, out var pinIndex, out var pin))
            {
                pinTitle = Comp<RankTitleComponent>(pin).RankTitle;
                var canMove = pinManager && reach && !(job is { } tj && roster.PinManagers.Contains(tj));
                up = canMove && pinIndex + 1 < progression.Thresholds.Count
                    && !_factionRank.IsFull(progression.Thresholds[pinIndex + 1].Entity);
                down = canMove && pinIndex > 0;
            }

            members.Add(new FactionRosterMember(user, name, onDuty, held, canChange, pinTitle, up, down));
        }

        var candidates = new List<FactionRosterCandidate>();
        if (limit > 0 && roster.Ranks.Count > 0)
        {
            foreach (var near in _lookup.GetEntitiesInRange<ActorComponent>(Transform(ui.Viewer).Coordinates,
                         roster.RecruitRange))
            {
                if (near.Owner != ui.Viewer && _mobState.IsAlive(near)
                    && !Holds(roster, near.Comp.PlayerSession.UserId, roster.Ranks[0]))
                {
                    candidates.Add(new FactionRosterCandidate(GetNetEntity(near), Name(near)));
                }
            }
        }

        var ranks = roster.Ranks.Select(r => _proto.Index(r).LocalizedName).ToList();
        var loading = _loading.Contains(roster.ID) || !_cache.ContainsKey(roster.ID);
        return new FactionRosterEuiState(Loc.GetString(roster.Name), ranks, members, candidates, loading, ui.Status);
    }

    private bool TryGetPinStep(
        EntityUid? body,
        ProtoId<JobPrototype>? job,
        out NCRRankPinProgressionPrototype progression,
        out int index,
        out EntityUid pin)
    {
        progression = default!;
        index = -1;
        pin = default;
        if (body is not { } b || job is not { } j || !_rankTitle.TryGetRankPin(b, out pin))
            return false;

        var found = _proto.EnumeratePrototypes<NCRRankPinProgressionPrototype>()
            .FirstOrDefault(p => p.Jobs.Contains(j));
        if (found == null)
            return false;

        progression = found;
        var pinProto = MetaData(pin).EntityPrototype?.ID;
        index = found.Thresholds.FindIndex(t => t.Entity.Id == pinProto);
        return index >= 0;
    }

    /// <summary>
    /// Grants or takes back one rank. Returns the message shown to the leader.
    /// </summary>
    public string SetRank(FactionRosterEui ui, NetUserId target, int rank, bool grant)
    {
        var roster = ui.Roster;
        var limit = RankLimit(roster, GetJob(ui.Viewer));
        if (rank < 0 || rank >= limit || !InReach(roster, ui.Viewer, target, limit))
            return Loc.GetString("faction-roster-not-allowed");

        var job = roster.Ranks[rank];
        if (Holds(roster, target, job) == grant)
            return Loc.GetString("faction-roster-no-change");

        if (grant)
            _whitelist.AddWhitelist(target, job);
        else
            _whitelist.RemoveWhitelist(target, job);

        var cache = _cache.GetValueOrDefault(roster.ID);
        var name = cache?.GetValueOrDefault(target)?.Name ?? (Body(target) is { } body ? Name(body) : target.ToString());
        if (cache != null)
        {
            if (!cache.TryGetValue(target, out var record))
                cache[target] = record = new RosterRecord(name, new HashSet<string>());

            if (grant)
                record.Held.Add(job.Id);
            else
                record.Held.Remove(job.Id);
        }

        _adminLog.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(ui.Viewer):actor} {(grant ? "granted" : "removed")} the {job} whitelist "
            + $"{(grant ? "to" : "from")} {name} ({target}) through the {roster.ID} faction roster");
        DirtyUis(roster.ID);

        var jobName = _proto.Index(job).LocalizedName;
        return Loc.GetString(grant ? "faction-roster-granted" : "faction-roster-removed",
            ("name", name), ("rank", jobName));
    }

    /// <summary>
    /// Moves a member's rank pin one step, now and for their later rounds. Returns the message shown to the leader.
    /// </summary>
    public string MovePin(FactionRosterEui ui, NetUserId target, bool promote)
    {
        var state = BuildState(ui);
        var row = state.Members.FirstOrDefault(m => m.User == target);
        var body = Body(target);
        if (row == null || !(promote ? row.CanPromotePin : row.CanDemotePin)
            || !TryGetPinStep(body, body is { } b ? GetJob(b) : null, out var progression, out var index, out var pin))
        {
            return Loc.GetString("faction-roster-not-allowed");
        }

        var next = progression.Thresholds[promote ? index + 1 : index - 1].Entity;
        var viewerName = Name(ui.Viewer);
        _factionRank.SetOverride(target, progression.ID, next, isCap: !promote, viewerName);

        var mob = body!.Value;
        QueueDel(pin);
        var newPin = Spawn(next, Transform(mob).Coordinates);
        if (!_inventory.TryEquip(mob, newPin, "neck", silent: true, force: true)
            && !_hands.TryPickupAnyHand(mob, newPin, checkActionBlocker: false))
        {
            _transform.DropNextTo(newPin, mob);
        }

        var title = Comp<RankTitleComponent>(newPin).RankTitle;
        _adminLog.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(ui.Viewer):actor} {(promote ? "promoted" : "demoted")} {ToPrettyString(mob):subject} "
            + $"to {title} through the {ui.Roster.ID} faction roster");
        DirtyUis(ui.Roster.ID);
        return Loc.GetString(promote ? "faction-roster-promoted" : "faction-roster-demoted",
            ("name", Name(mob)), ("rank", title));
    }

    /// <summary>
    /// Recruits a nearby player onto the lowest rank. Returns the message shown to the leader.
    /// </summary>
    public string Recruit(FactionRosterEui ui, NetEntity target)
    {
        var state = BuildState(ui);
        if (state.Candidates.All(c => c.Entity != target)
            || !TryComp<ActorComponent>(GetEntity(target), out var actor))
        {
            return Loc.GetString("faction-roster-not-allowed");
        }

        return SetRank(ui, actor.PlayerSession.UserId, 0, grant: true);
    }
}
