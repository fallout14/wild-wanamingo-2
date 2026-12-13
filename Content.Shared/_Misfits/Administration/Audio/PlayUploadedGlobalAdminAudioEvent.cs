// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/LoreMasterAudioEvent.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration.Audio;

/// <summary>
/// Tells every client to play admin-uploaded audio globally, unless they turned admin sounds off.
/// </summary>
[Serializable, NetSerializable]
public sealed class PlayUploadedGlobalAdminAudioEvent(byte[] data, string extension, float volume) : EntityEventArgs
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
    /// Playback volume in decibels.
    /// </summary>
    public float Volume { get; } = volume;
}
