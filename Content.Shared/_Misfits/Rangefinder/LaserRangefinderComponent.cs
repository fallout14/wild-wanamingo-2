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
///     Handheld laser rangefinder. Pointing it at a spot and holding the laser there logs that
///     spot's map coordinates, which is how a mortar crew gets something to dial into a mortar.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(LaserRangefinderSystem))]
public sealed partial class LaserRangefinderComponent : Component
{
    /// <summary>
    ///     Furthest spot the laser can be ranged, in tiles.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float Range = 30f;

    /// <summary>
    ///     How long the laser has to be held on a spot before it reports a reading.
    /// </summary>
    [DataField, AutoNetworkedField]
    public TimeSpan TargetDelay = TimeSpan.FromSeconds(0.75);

    /// <summary>
    ///     Played when the laser gets its reading.
    /// </summary>
    [DataField, AutoNetworkedField]
    public SoundSpecifier? LaserSound = new SoundPathSpecifier("/Audio/Weapons/Guns/Gunshots/laser.ogg", AudioParams.Default.WithVolume(-4f));

    /// <summary>
    ///     Last reading taken, kept so it can be looked up again by examining the rangefinder.
    /// </summary>
    [DataField, AutoNetworkedField]
    public Vector2i? LastTarget;
}
