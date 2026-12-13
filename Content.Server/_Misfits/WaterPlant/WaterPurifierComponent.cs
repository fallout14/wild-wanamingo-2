// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/WaterPlant/WaterPlantSystem.cs
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;

namespace Content.Server._Misfits.WaterPlant;

/// <summary>
/// A water treatment machine that slowly fills its own tank, but only while it has power.
/// </summary>
[RegisterComponent, Access(typeof(WaterPurifierSystem))]
public sealed partial class WaterPurifierComponent : Component
{
    /// <summary>
    /// Name of the solution that receives the water.
    /// </summary>
    [DataField]
    public string Solution = "well";

    /// <summary>
    /// Reagent added each interval.
    /// </summary>
    [DataField]
    public ProtoId<ReagentPrototype> Reagent = "Water";

    /// <summary>
    /// Units added each interval.
    /// </summary>
    [DataField]
    public FixedPoint2 Amount = 1;

    /// <summary>
    /// Time between fills.
    /// </summary>
    [DataField]
    public TimeSpan Interval = TimeSpan.FromSeconds(1);

    /// <summary>
    /// When the next fill happens.
    /// </summary>
    [ViewVariables]
    public TimeSpan NextUpdate;

    /// <summary>
    /// Cached tank solution.
    /// </summary>
    [ViewVariables]
    public Entity<SolutionComponent>? SolutionRef;
}
