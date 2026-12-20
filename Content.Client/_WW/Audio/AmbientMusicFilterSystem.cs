// WW: Keeps Wizden's space-station ambient music from playing; only Fallout (F14) ambient music plays.
using Content.Client.Audio;
using Content.Shared.Audio;
using Content.Shared.EntityConditions;
using Robust.Client.Player;
using Robust.Shared.Prototypes;

namespace Content.Client._WW.Audio;

/// <summary>
/// Cancels the ambient music roll when the track that would win is not a Fallout one. Wizden's ambientMusic
/// prototypes stay loaded and untouched; they just never play.
/// </summary>
/// <remarks>
/// <see cref="ContentAudioSystem"/> picks the highest-priority ambientMusic whose conditions pass. This system makes
/// the same pick and cancels it if the winner isn't Fallout. Fallout tracks therefore use priorities above every
/// Wizden one (checked by <c>AmbientMusicFilterTest</c>), so a Wizden track can only win where no Fallout track
/// applies, and there the result is silence.
/// </remarks>
public sealed partial class AmbientMusicFilterSystem : EntitySystem
{
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedEntityConditionsSystem _conditions = default!;

    /// <summary>
    /// Every Fallout prototype ID starts with this, so it marks the ambient music allowed to play.
    /// </summary>
    public const string FalloutIdPrefix = "F14";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PlayAmbientMusicEvent>(OnPlayAmbientMusic);
    }

    /// <summary>
    /// Whether an ambientMusic prototype is allowed to play in Wild Wanamingo.
    /// </summary>
    public static bool IsAllowed(string ambientMusicId)
    {
        return ambientMusicId.StartsWith(FalloutIdPrefix, StringComparison.Ordinal);
    }

    private void OnPlayAmbientMusic(ref PlayAmbientMusicEvent ev)
    {
        if (ev.Cancelled || _player.LocalEntity is not { } player)
            return;

        AmbientMusicPrototype? winner = null;

        foreach (var music in _proto.EnumeratePrototypes<AmbientMusicPrototype>())
        {
            if (winner != null && music.Priority <= winner.Priority)
                continue;

            if (_conditions.TryConditions(player, music.Conditions))
                winner = music;
        }

        if (winner != null && !IsAllowed(winner.ID))
            ev.Cancelled = true;
    }
}
