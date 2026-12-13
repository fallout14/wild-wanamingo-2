// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/GameTicking/GameTicker.FactionMetrics.cs
// Changed for Wild Wanamingo: a standalone system instead of a GameTicker partial, keyed on WW2's F14 departments.
using System.Linq;
using Content.Server.GameTicking;
using Content.Server.Roles.Jobs;
using Content.Shared.GameTicking;
using Content.Shared.Mobs.Systems;
using Content.Shared.Players;
using Content.Shared.Roles;
using Prometheus;
using Robust.Server.DataMetrics;
using Robust.Server.Player;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;

namespace Content.Server._Misfits.FactionMetrics;

/// <summary>
/// Reports how many connected players are alive or critical in each faction, as the Prometheus gauge
/// ss14_faction_player_count{faction}. A faction is any department with a Jobs tab page, plus Wastelanders.
/// </summary>
public sealed partial class FactionMetricsSystem : EntitySystem
{
    [Dependency] private IMetricsManager _metrics = default!;
    [Dependency] private IPlayerManager _playerManager = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private ServerGameTicker _gameTicker = default!;
    [Dependency] private JobSystem _jobs = default!;
    [Dependency] private MobStateSystem _mobState = default!;

    /// <summary>
    /// The no-faction department that still gets its own series.
    /// </summary>
    private static readonly ProtoId<DepartmentPrototype> WastelanderDepartment = "F14Wastelander";

    private static readonly Gauge FactionPlayerCount = Metrics.CreateGauge(
        "ss14_faction_player_count",
        "Connected players currently alive or critical in the round, grouped by their job faction.",
        "faction");

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();
        _metrics.UpdateMetrics += UpdateMetrics;
    }

    /// <inheritdoc/>
    public override void Shutdown()
    {
        base.Shutdown();
        _metrics.UpdateMetrics -= UpdateMetrics;
    }

    private void UpdateMetrics()
    {
        var counts = new Dictionary<string, int>();
        var jobFactions = new Dictionary<string, string>();

        // Every faction keeps a series, even at zero, so dashboards don't show gaps.
        foreach (var department in _prototypes.EnumeratePrototypes<DepartmentPrototype>()
                     .OrderBy(d => d.ID, StringComparer.Ordinal))
        {
            if (department.UiCategory == DepartmentUICategory.NoFaction && department.ID != WastelanderDepartment)
                continue;

            counts.TryAdd(department.ID, 0);
            foreach (var role in department.Roles)
            {
                jobFactions.TryAdd(role.Id, department.ID);
            }
        }

        if (_gameTicker.RunLevel == GameRunLevel.InRound)
        {
            foreach (var session in _playerManager.Sessions)
            {
                if (session.Status != SessionStatus.InGame
                    || !_gameTicker.UserHasJoinedGame(session)
                    || session.AttachedEntity is not { } attached
                    || !_mobState.IsAlive(attached) && !_mobState.IsCritical(attached)
                    || session.GetMind() is not { } mind
                    || !_jobs.MindTryGetJob(mind, out var job)
                    || !jobFactions.TryGetValue(job.ID, out var faction))
                {
                    continue;
                }

                counts[faction]++;
            }
        }

        foreach (var (faction, count) in counts)
        {
            FactionPlayerCount.WithLabels(faction).Set(count);
        }
    }
}
