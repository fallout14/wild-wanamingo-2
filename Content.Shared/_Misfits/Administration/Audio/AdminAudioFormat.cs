// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/AdminAudioFormat.cs
namespace Content.Shared._Misfits.Administration.Audio;

/// <summary>
/// Recognises admin audio uploads by their file header. The server converts MP3 to WAV before playback because
/// the sandboxed client can't decode MP3.
/// </summary>
public static class AdminAudioFormat
{
    /// <summary>
    /// Largest file an admin may upload: 3 MiB.
    /// </summary>
    public const int MaxUploadBytes = 3 * 1024 * 1024;

    /// <summary>
    /// Largest audio sent to clients for playback: 24 MiB, below the default 32 MiB network fragment limit.
    /// Decoded MP3s are bigger than the upload.
    /// </summary>
    public const int MaxPlaybackBytes = 24 * 1024 * 1024;

    public const string Ogg = "ogg";
    public const string Wav = "wav";
    public const string Mp3 = "mp3";

    /// <summary>
    /// Smallest valid file: a 44-byte WAV header.
    /// </summary>
    private const int MinBytes = 44;

    /// <summary>
    /// Detects the file type from its header.
    /// </summary>
    /// <returns>False if the data is too small, too big, or not OGG, RIFF/WAVE or MP3.</returns>
    public static bool TryGetExtension(byte[] data, out string extension, int maxBytes = MaxUploadBytes)
    {
        extension = string.Empty;
        if (data.Length < MinBytes || data.Length > maxBytes)
            return false;

        if (data[0] == 'O' && data[1] == 'g' && data[2] == 'g' && data[3] == 'S')
        {
            extension = Ogg;
            return true;
        }

        if (data[0] == 'R' && data[1] == 'I' && data[2] == 'F' && data[3] == 'F'
            && data[8] == 'W' && data[9] == 'A' && data[10] == 'V' && data[11] == 'E')
        {
            extension = Wav;
            return true;
        }

        // An ID3 tag, or a bare MPEG frame sync (11 set bits).
        if ((data[0] == 'I' && data[1] == 'D' && data[2] == '3')
            || (data[0] == 0xFF && (data[1] & 0xE0) == 0xE0))
        {
            extension = Mp3;
            return true;
        }

        return false;
    }
}
