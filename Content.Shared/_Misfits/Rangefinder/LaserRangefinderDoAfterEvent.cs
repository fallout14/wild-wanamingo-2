// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Rangefinder/LaserRangefinder.cs
using Content.Shared.Coordinates;
using Content.Shared.Coordinates.Helpers;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.GameStates;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Rangefinder;

/// <summary>
/// Do-after for holding the laser on a spot; carries the spot being ranged.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class LaserRangefinderDoAfterEvent : SimpleDoAfterEvent
{
    /// <summary>
    /// The spot being ranged.
    /// </summary>
    public readonly NetCoordinates Coordinates;

    public LaserRangefinderDoAfterEvent(NetCoordinates coordinates)
    {
        Coordinates = coordinates;
    }
}
