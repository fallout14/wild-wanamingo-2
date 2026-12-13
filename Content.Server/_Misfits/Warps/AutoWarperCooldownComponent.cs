// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/Warps/AutoWarperSystem.cs
namespace Content.Server._Misfits.Warps;

/// <summary>
/// Blocks a return trip until the delay passes and the traveller has stepped off the arrival endpoints.
/// </summary>
[RegisterComponent]
public sealed partial class AutoWarperCooldownComponent : Component
{
    /// <summary>
    /// Earliest time another warp may start.
    /// </summary>
    [ViewVariables]
    public TimeSpan ExpiresAt;

    /// <summary>
    /// Prototype of the endpoints the traveller arrives on.
    /// </summary>
    [ViewVariables]
    public string ArrivalPrototypeId = string.Empty;

    /// <summary>
    /// Whether the move has happened yet.
    /// </summary>
    [ViewVariables]
    public bool HasArrived;

    /// <summary>
    /// Whether the traveller has walked clear of every arrival endpoint since arriving.
    /// </summary>
    [ViewVariables]
    public bool HasLeftDestination;
}
