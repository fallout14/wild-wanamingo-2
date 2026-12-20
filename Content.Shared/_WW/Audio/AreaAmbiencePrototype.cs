// WW: Prototype for looping per-area background sound (wasteland wind, cave drips, vault hum).
using Content.Shared.Audio;
using Content.Shared.EntityConditions;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Shared._WW.Audio;

/// <summary>
/// A background loop for one kind of area. The client plays the highest-priority area ambience whose conditions
/// pass for the local player, loops it without gaps, and crossfades when the player moves into another area.
/// Unlike <see cref="AmbientMusicPrototype"/>, which plays one clip and then waits, this never goes silent while
/// the player stays in the area.
/// </summary>
[Prototype]
public sealed partial class AreaAmbiencePrototype : IPrototype
{
    /// <inheritdoc/>
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Areas are checked from highest to lowest priority, and the first whose conditions pass is played.
    /// Give every area a different priority so the choice never depends on load order.
    /// </summary>
    [DataField]
    public int Priority;

    /// <summary>
    /// The loop to play. A collection picks one file at random each time the player enters the area.
    /// <c>params.volume</c> is the base volume in decibels before the player's Ambience slider is applied.
    /// The sound plays without position, so stereo files are allowed.
    /// </summary>
    [DataField(required: true), AllowStereo]
    public SoundSpecifier Sound = default!;

    /// <summary>
    /// Conditions checked against the local player's entity, usually a <c>NearbyTilesPercentCondition</c>.
    /// With no conditions the area always applies, which suits a lowest-priority fallback.
    /// </summary>
    [DataField]
    public EntityCondition[]? Conditions;

    /// <summary>
    /// Seconds to fade this loop in when the player enters the area, and out when they leave it.
    /// </summary>
    [DataField]
    public float FadeSeconds = 3f;
}
