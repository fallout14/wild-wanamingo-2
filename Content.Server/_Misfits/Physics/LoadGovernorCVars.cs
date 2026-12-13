// Ported from fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/Physics/LoadGovernorCVars.cs
// Changed for Wild Wanamingo: thresholds are fractions of the tick budget instead of fixed milliseconds, and the
// AI re-plan step was dropped (Wizden's HTN has no replan-rate setting).
using Robust.Shared.Configuration;

namespace Content.Server._Misfits.Physics;

/// <summary>
/// Settings for <see cref="LoadGovernorSystem"/>.
/// </summary>
[CVarDefs]
public sealed class LoadGovernorCVars
{
    /// <summary>
    /// Turns the load governor on or off. Off puts everything it changed back to normal.
    /// </summary>
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("governor.enabled", true, CVar.SERVERONLY);

    /// <summary>
    /// Fraction of the tick budget (1 / <c>net.tickrate</c> seconds) that counts as "about to fall behind".
    /// If the average tick stays above it, the governor turns things down one step. At 30 ticks a second the
    /// budget is 33.3 ms, so 0.9 is 30 ms.
    /// </summary>
    public static readonly CVarDef<float> HighFraction =
        CVarDef.Create("governor.high_fraction", 0.9f, CVar.SERVERONLY);

    /// <summary>
    /// Fraction of the tick budget below which the governor turns things back up one step. 0.66 is 22 ms at 30
    /// ticks a second.
    /// </summary>
    public static readonly CVarDef<float> LowFraction =
        CVarDef.Create("governor.low_fraction", 0.66f, CVar.SERVERONLY);

    /// <summary>
    /// Seconds the server has to stay too busy before the governor steps down.
    /// </summary>
    public static readonly CVarDef<float> StepDownSeconds =
        CVarDef.Create("governor.step_down_seconds", 30f, CVar.SERVERONLY);

    /// <summary>
    /// Seconds the server has to stay calm before the governor steps back up. Longer than stepping down so it
    /// doesn't flip back and forth.
    /// </summary>
    public static readonly CVarDef<float> StepUpSeconds =
        CVarDef.Create("governor.step_up_seconds", 180f, CVar.SERVERONLY);

    /// <summary>
    /// The furthest the governor may turn things down, 0 to 3. 0 only watches. 1 (the default) is physics only;
    /// 2 and 3 make mobs wake closer, which players notice, so they are only used if raised by hand.
    /// </summary>
    public static readonly CVarDef<int> MaxLevel =
        CVarDef.Create("governor.max_level", 1, CVar.SERVERONLY);

    /// <summary>
    /// Multiplier on how close a player must be before a sleeping proximity mob wakes. 1 is normal; 0.75 wakes
    /// mobs at three quarters of their usual distance. The governor sets this, but it works by hand too.
    /// </summary>
    public static readonly CVarDef<float> NpcWakeRangeScale =
        CVarDef.Create("governor.npc_wake_range_scale", 1f, CVar.SERVERONLY);
}
