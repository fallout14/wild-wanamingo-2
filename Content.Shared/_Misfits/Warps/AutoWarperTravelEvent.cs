// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Warps/AutoWarperEvents.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Warps;

/// <summary>
/// Server to client: fade to black and show "Traveling" for this long while an auto-warper moves the player.
/// </summary>
[Serializable, NetSerializable]
public sealed class AutoWarperTravelEvent(float durationSeconds) : EntityEventArgs
{
    /// <summary>
    /// Total fade time in seconds.
    /// </summary>
    public readonly float DurationSeconds = durationSeconds;
}
