// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/Warps/AutoWarperSystem.cs
namespace Content.Server._Misfits.Warps;

/// <summary>
/// Put on a map entity to skip the arrival toast for that map.
/// </summary>
[RegisterComponent]
public sealed partial class AutoWarperSuppressWelcomeComponent : Component;
