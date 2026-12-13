// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/Administration/AdminMp3Converter.cs
using System.IO;
using Content.Shared._Misfits.Administration.Audio;
using NLayer;

namespace Content.Server._Misfits.Administration.Audio;

/// <summary>
/// Decodes admin MP3 uploads on the server into 16-bit PCM WAV, which the sandboxed client can play.
/// </summary>
public static class AdminMp3Converter
{
    private const int WavHeaderBytes = 44;
    private const int BytesPerSample = 2;

    /// <summary>
    /// Decodes <paramref name="data"/> to a WAV file.
    /// </summary>
    /// <exception cref="InvalidDataException">The MP3 isn't mono or stereo, or decodes past
    /// <see cref="AdminAudioFormat.MaxPlaybackBytes"/>.</exception>
    public static byte[] DecodeToWav(byte[] data)
    {
        using var input = new MemoryStream(data);
        using var mp3 = new MpegFile(input);
        if (mp3.Channels is not (1 or 2) || mp3.SampleRate <= 0)
            throw new InvalidDataException("The MP3 must have one or two channels.");

        using var output = new MemoryStream();
        using var writer = new BinaryWriter(output);

        // RIFF/WAVE header; the two size fields are filled in once the length is known.
        writer.Write("RIFF"u8);
        writer.Write(0);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short) 1);
        writer.Write((short) mp3.Channels);
        writer.Write(mp3.SampleRate);
        writer.Write(mp3.SampleRate * mp3.Channels * BytesPerSample);
        writer.Write((short) (mp3.Channels * BytesPerSample));
        writer.Write((short) (BytesPerSample * 8));
        writer.Write("data"u8);
        writer.Write(0);

        var samples = new float[8192];
        int count;
        while ((count = mp3.ReadSamples(samples, 0, samples.Length)) > 0)
        {
            if (output.Length + count * (long) BytesPerSample > AdminAudioFormat.MaxPlaybackBytes)
                throw new InvalidDataException("Decoded MP3 exceeds the playback size limit.");

            for (var i = 0; i < count; i++)
            {
                writer.Write((short) (Math.Clamp(samples[i], -1f, 1f) * short.MaxValue));
            }
        }

        var length = checked((int) output.Length);
        output.Position = 4;
        writer.Write(length - 8);
        output.Position = WavHeaderBytes - 4;
        writer.Write(length - WavHeaderBytes);
        return output.ToArray();
    }
}
