// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/SpecialStats/Components/N14SpecialStatRequirementComponent.cs
// #Misfits Add - Generic SPECIAL stat requirement gate for items
using Content.Shared._Misfits.Special;
using Robust.Shared.Localization;

namespace Content.Shared._Misfits.SpecialStats.Components;

/// <summary>
/// Refuses wielding, use-in-hand and firing unless the user's effective SPECIAL stats meet every minimum.
/// Generalises the old super-heavy weapon marker, which hardcoded a single Strength check:
/// <code>
/// - type: N14SpecialStatRequirement
///   minimumStats:
///     Strength: 7
///   bypassWithPowerArmor: true
/// </code>
/// Values are compared against the clamped effective stat (1-10, neutral 5), so drug and clothing modifiers count.
/// </summary>
[RegisterComponent]
public sealed partial class N14SpecialStatRequirementComponent : Component
{
    /// <summary>
    /// Minimum effective value required for each stat; every entry must be met.
    /// </summary>
    [DataField]
    public Dictionary<SpecialStat, int> MinimumStats = new();

    /// <summary>
    /// Wearing power armor bypasses the requirement entirely.
    /// </summary>
    [DataField]
    public bool BypassWithPowerArmor;

    /// <summary>
    /// Entities without a SPECIAL component read as the neutral 5; enable this to let them through regardless.
    /// </summary>
    [DataField]
    public bool AllowNonSpecialEntities;

    /// <summary>
    /// Popup shown when a requirement is not met; format arguments are stat and required.
    /// </summary>
    [DataField]
    public LocId Popup = "special-stat-requirement-too-low";
}
