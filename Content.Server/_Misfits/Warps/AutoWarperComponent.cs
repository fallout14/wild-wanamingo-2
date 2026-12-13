// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/Warps/AutoWarperSystem.cs
namespace Content.Server._Misfits.Warps;

/// <summary>
/// Makes this endpoint a walk-over warp to the opposite endpoint of its pair (F14WarperPointAtoB to F14WarperPointBtoA).
/// </summary>
[RegisterComponent]
public sealed partial class AutoWarperComponent : Component;
