// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Warps/AutoWarperEvents.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Warps;

/// <summary>
/// Server to client: the player arrived on another map; show its name in a corner toast.
/// </summary>
[Serializable, NetSerializable]
public sealed class AutoWarperArrivalEvent(string placeName) : EntityEventArgs
{
    /// <summary>
    /// The grid or map name of the destination.
    /// </summary>
    public readonly string PlaceName = placeName;
}
