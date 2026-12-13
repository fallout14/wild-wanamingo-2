// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/GlobalAdminAudioUploadResultEvent.cs
// Changed for Wild Wanamingo: carries a locale ID instead of English text.
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration.Audio;

/// <summary>
/// Tells the uploading admin whether their audio upload worked.
/// </summary>
[Serializable, NetSerializable]
public sealed class AdminAudioUploadResultEvent(bool success, string message) : EntityEventArgs
{
    /// <summary>
    /// True if the audio is now playing.
    /// </summary>
    public bool Success { get; } = success;

    /// <summary>
    /// Locale ID of the message to show the admin.
    /// </summary>
    public string Message { get; } = message;
}
