// Ported from fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/Physics/LoadGovernorSystem.cs
// Changed for Wild Wanamingo: thresholds follow net.tickrate, and the AI re-plan steps were dropped.
using Prometheus;
using Robust.Shared;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Server._Misfits.Physics;

/// <summary>
/// Watches how long each tick takes. If it stays close to the tick budget it turns one thing down; if it stays
/// well under for a few minutes it turns the last thing back up.
/// </summary>
/// <remarks>
/// Steps, from least to most noticeable:
/// 1. physics runs once per tick instead of substepping to <c>physics.target_minimum_tickrate</c>;
/// 2. proximity mobs wake at 75% of their normal distance;
/// 3. proximity mobs wake at 60% of their normal distance.
/// Only step 1 is allowed by default (<c>governor.max_level 1</c>). Nothing is saved: a restart starts from the
/// config again, and turning the governor off restores the config values.
/// </remarks>
public sealed partial class LoadGovernorSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;

    private const int HighestLevel = 3;

    private static readonly TimeSpan SampleInterval = TimeSpan.FromSeconds(5);

    /// <summary>
    /// The engine's own tick-time histogram (the same one Grafana shows). Prometheus returns the existing metric
    /// because the name and buckets match the engine's <c>GameLoop</c> definition.
    /// </summary>
    private static readonly Histogram TickTime = Metrics.CreateHistogram(
        "robust_game_loop_frametime",
        "Histogram of frametimes in ms",
        new HistogramConfiguration
        {
            Buckets = Histogram.ExponentialBuckets(.001, 1.5, 10),
        });

    private static readonly Gauge LevelGauge = Metrics.CreateGauge(
        "ss14_load_governor_level",
        "How many steps the load governor has turned things down. 0 is normal.");

    private static readonly Gauge AverageGauge = Metrics.CreateGauge(
        "ss14_load_governor_tick_ms",
        "Average time per tick over the last reading, as the load governor sees it.");

    private int _basePhysicsTickrate;
    private float _baseWakeScale;
    private bool _haveBaseline;

    private bool _enabled;
    private float _highFraction;
    private float _lowFraction;
    private float _stepDownSeconds;
    private float _stepUpSeconds;
    private int _maxLevel;

    private int _level;
    private TimeSpan _nextSample;
    private TimeSpan _lastChange;
    private double _lastSum;
    private long _lastCount;

    private float _busySeconds;
    private float _calmSeconds;

    public override void Initialize()
    {
        base.Initialize();

        Subs.CVar(_cfg, LoadGovernorCVars.Enabled, OnEnabledChanged, true);
        Subs.CVar(_cfg, LoadGovernorCVars.HighFraction, value => _highFraction = value, true);
        Subs.CVar(_cfg, LoadGovernorCVars.LowFraction, value => _lowFraction = value, true);
        Subs.CVar(_cfg, LoadGovernorCVars.StepDownSeconds, value => _stepDownSeconds = value, true);
        Subs.CVar(_cfg, LoadGovernorCVars.StepUpSeconds, value => _stepUpSeconds = value, true);
        Subs.CVar(_cfg, LoadGovernorCVars.MaxLevel, value => _maxLevel = Math.Clamp(value, 0, HighestLevel), true);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // Real time, not CurTime: this measures the server itself and must keep running while the game is paused.
        var now = _timing.RealTime;
        if (now < _nextSample)
            return;

        _nextSample = now + SampleInterval;

        var sum = TickTime.Sum;
        var count = TickTime.Count;
        var ticks = count - _lastCount;
        var seconds = sum - _lastSum;
        _lastSum = sum;
        _lastCount = count;

        if (ticks <= 0)
            return;

        var averageMs = (float) (seconds / ticks * 1000.0);
        AverageGauge.Set(averageMs);

        if (!_enabled)
            return;

        TakeBaseline();

        var tickrate = _cfg.GetCVar(CVars.NetTickrate);

        // A reading with far fewer ticks than normal is a map load or a hitch, not steady load, so skip it.
        var expectedTicks = SampleInterval.TotalSeconds * tickrate;
        if (ticks < expectedTicks * 0.5)
        {
            _busySeconds = 0;
            _calmSeconds = 0;
            return;
        }

        var budgetMs = 1000f / tickrate;
        var sampleSeconds = (float) SampleInterval.TotalSeconds;
        if (averageMs > budgetMs * _highFraction)
        {
            _busySeconds += sampleSeconds;
            _calmSeconds = 0;
        }
        else if (averageMs < budgetMs * _lowFraction)
        {
            _calmSeconds += sampleSeconds;
            _busySeconds = 0;
        }
        else
        {
            // In between: hold the current level.
            _busySeconds = 0;
            _calmSeconds = 0;
        }

        // Give the last change time to show up in the numbers before judging again.
        if (now - _lastChange < TimeSpan.FromSeconds(_stepDownSeconds))
            return;

        if (_busySeconds >= _stepDownSeconds && _level < _maxLevel)
            SetLevel(_level + 1, $"ticks averaging {averageMs:F1} ms for {_busySeconds:F0}s");
        else if (_calmSeconds >= _stepUpSeconds && _level > 0)
            SetLevel(_level - 1, $"ticks averaging {averageMs:F1} ms for {_calmSeconds:F0}s");
        else if (_level > _maxLevel)
            SetLevel(_maxLevel, "max level lowered");
    }

    private void OnEnabledChanged(bool enabled)
    {
        _enabled = enabled;
        if (!enabled)
            SetLevel(0, "governor turned off");
    }

    private void TakeBaseline()
    {
        if (_haveBaseline)
            return;

        _basePhysicsTickrate = _cfg.GetCVar(CVars.TargetMinimumTickrate);
        _baseWakeScale = _cfg.GetCVar(LoadGovernorCVars.NpcWakeRangeScale);
        _haveBaseline = true;
    }

    private (int PhysicsTickrate, float WakeScale) GetSettingsFor(int level)
    {
        // Physics at the net tickrate means one physics step per tick instead of substeps.
        var oneStepPerTick = Math.Min(_basePhysicsTickrate, _cfg.GetCVar(CVars.NetTickrate));
        return level switch
        {
            <= 0 => (_basePhysicsTickrate, _baseWakeScale),
            1 => (oneStepPerTick, _baseWakeScale),
            2 => (oneStepPerTick, Math.Min(_baseWakeScale, 0.75f)),
            _ => (oneStepPerTick, Math.Min(_baseWakeScale, 0.6f)),
        };
    }

    private void SetLevel(int level, string reason)
    {
        if (!_haveBaseline)
        {
            LevelGauge.Set(0);
            return;
        }

        level = Math.Max(0, level);
        if (level == _level)
            return;

        var (physicsTickrate, wakeScale) = GetSettingsFor(level);
        _cfg.SetCVar(CVars.TargetMinimumTickrate, physicsTickrate);
        _cfg.SetCVar(LoadGovernorCVars.NpcWakeRangeScale, wakeScale);

        Log.Info($"Load governor {_level} -> {level} ({reason}). Physics {physicsTickrate}, wake distance x{wakeScale}");

        _level = level;
        _lastChange = _timing.RealTime;
        _busySeconds = 0;
        _calmSeconds = 0;
        LevelGauge.Set(level);
    }
}
