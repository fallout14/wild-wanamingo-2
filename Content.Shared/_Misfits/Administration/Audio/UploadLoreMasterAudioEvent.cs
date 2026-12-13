// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/LoreMasterAudioEvent.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration.Audio;

/// <summary>
/// Sent by an admin client with an audio file to play around the admin's own entity.
/// </summary>
[Serializable, NetSerializable]
public sealed class UploadLoreMasterAudioEvent(byte[] data, string extension) : EntityEventArgs
{
    /// <summary>
    /// Raw file bytes (OGG, PCM WAV or MP3), at most <see cref="AdminAudioFormat.MaxUploadBytes"/>.
    /// </summary>
    public byte[] Data { get; } = data;

    /// <summary>
    /// File type the client detected; the server checks it against the bytes.
    /// </summary>
    public string Extension { get; } = extension;
}
