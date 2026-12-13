// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/LoreMasterAudioEvent.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration.Audio;

/// <summary>
/// Tells clients near the admin to play uploaded audio at the admin's entity.
/// </summary>
[Serializable, NetSerializable]
public sealed class PlayLoreMasterAudioEvent(byte[] data, string extension, NetEntity source) : EntityEventArgs
{
    /// <summary>
    /// Audio bytes; MP3 uploads arrive already converted to WAV.
    /// </summary>
    public byte[] Data { get; } = data;

    /// <summary>
    /// File type of <see cref="Data"/>: <c>ogg</c> or <c>wav</c>.
    /// </summary>
    public string Extension { get; } = extension;

    /// <summary>
    /// Entity the sound plays from.
    /// </summary>
    public NetEntity Source { get; } = source;
}
