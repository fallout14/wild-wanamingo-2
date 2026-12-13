// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_RMC14/Mortar/MortarImpactCameraComponent.cs
namespace Content.Shared._RMC14.Mortar;

/// <summary>
/// Marks the camera an illumination round leaves at its impact point.
/// </summary>
[RegisterComponent]
[Access(typeof(SharedMortarSystem))]
public sealed partial class MortarImpactCameraComponent : Component;
