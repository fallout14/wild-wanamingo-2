// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_RMC14/Mortar/MortarShellComponent.cs
using Content.Shared.Chemistry.Components;
using Content.Shared.Damage;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._RMC14.Mortar;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(SharedMortarSystem))]
public sealed partial class MortarShellComponent : Component
{
    [DataField, AutoNetworkedField]
    public TimeSpan LoadDelay = TimeSpan.FromSeconds(1.5);

    [DataField, AutoNetworkedField]
    public TimeSpan TravelDelay = TimeSpan.FromSeconds(4.5);

    [DataField, AutoNetworkedField]
    public TimeSpan ImpactWarningDelay = TimeSpan.FromSeconds(2.5);

    [DataField, AutoNetworkedField]
    public TimeSpan ImpactDelay = TimeSpan.FromSeconds(4.5);

    /// <summary>
    /// Tile fire spawned across the impact point, if any.
    /// </summary>
    [DataField]
    public EntProtoId? FireTilePrototype;

    /// <summary>
    /// Diamond radius, in tiles, of the fire spawned by <see cref="FireTilePrototype"/>.
    /// </summary>
    [DataField]
    public int FireRange = 5;

    /// <summary>
    /// Smoke cloud released on impact, if any.
    /// </summary>
    [DataField]
    public MortarSmokePayload? Smoke;

    /// <summary>
    /// Electromagnetic pulse released on impact, if any.
    /// </summary>
    [DataField]
    public MortarEmpPayload? Emp;

    /// <summary>
    /// Prototype spawned at the impact point and lit at once, if any.
    /// </summary>
    [DataField]
    public EntProtoId? ImpactSpawn;

    /// <summary>
    /// Camera dropped on the impact point, if any.
    /// </summary>
    [DataField]
    public EntProtoId? ImpactCamera;

    /// <summary>
    /// Noise the shell makes where it comes down.
    /// </summary>
    [DataField]
    public SoundSpecifier? LandSound;

    /// <summary>
    /// Radioactive splash left around the impact point, if any.
    /// </summary>
    [DataField]
    public MortarRadiationPayload? Radiation;

    /// <summary>
    /// Damage dealt to everything on the impact tile, if any.
    /// </summary>
    [DataField]
    public DamageSpecifier? KineticDamage;

    /// <summary>
    /// Whether the casing survives the impact to be collected and fired again.
    /// </summary>
    [DataField]
    public bool Reusable;
}

/// <summary>
/// Parameters for the pulse a shell releases on impact.
/// </summary>
[DataDefinition]
public sealed partial class MortarEmpPayload
{
    /// <summary>
    /// Radius, in tiles, of the pulse.
    /// </summary>
    [DataField]
    public float Range = 6f;

    /// <summary>
    /// Charge drained from every battery caught in the pulse.
    /// </summary>
    [DataField]
    public float EnergyConsumption = 2700000f;

    /// <summary>
    /// How long, in seconds, anything electronics-bearing stays dead.
    /// </summary>
    [DataField]
    public float DisableDuration = 30f;
}

/// <summary>
/// Parameters for the radioactive splash a shell leaves behind.
/// </summary>
[DataDefinition]
public sealed partial class MortarRadiationPayload
{
    /// <summary>
    /// Splatter spawned across the impact area.
    /// </summary>
    [DataField]
    public EntProtoId Prototype = "F14MortarUraniumSplatter";

    /// <summary>
    /// Diamond radius, in tiles, of the splashed area.
    /// </summary>
    [DataField]
    public int Range = 3;

    /// <summary>
    /// How many splatters are scattered across that area.
    /// </summary>
    [DataField]
    public int Count = 6;

    /// <summary>
    /// Seconds each splatter keeps radiating before it burns out.
    /// </summary>
    [DataField]
    public float Duration = 45f;
}

/// <summary>
/// Parameters for the smoke cloud a shell leaves behind.
/// </summary>
[DataDefinition]
public sealed partial class MortarSmokePayload
{
    /// <summary>
    /// Smoke entity to spawn. Foam or a reagent cloud can be used here as well.
    /// </summary>
    [DataField]
    public EntProtoId Prototype = "Smoke";

    /// <summary>
    /// How long, in seconds, the cloud lasts once spread.
    /// </summary>
    [DataField]
    public float Duration = 30f;

    /// <summary>
    /// How many tiles the cloud spreads to.
    /// </summary>
    [DataField]
    public int Spread = 25;

    /// <summary>
    /// Reagents carried by the cloud, if any.
    /// </summary>
    [DataField]
    public Solution Solution = new();
}
