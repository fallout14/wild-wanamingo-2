// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/Security/NetSerializerGuard.cs
using System.IO;
using HarmonyLib;
using NetSerializer;

namespace Content.Server._Misfits.Security;

/// <summary>
/// Patches NetSerializer's string and byte-array readers so a length prefix larger than the bytes left in
/// the message throws instead of allocating. Without it a client can send a tiny packet that claims a
/// multi-gigabyte string and make the server allocate it.
/// </summary>
public static class NetSerializerGuard
{
    private const string HarmonyId = "misfits.netserializer-guard";

    private static bool _applied;

    /// <summary>
    /// Installs the patches once. Safe to call again; later calls do nothing.
    /// </summary>
    public static void Apply(ISawmill log)
    {
        if (_applied)
            return;

        var harmony = new Harmony(HarmonyId);

        var readString = AccessTools.Method(typeof(Primitives),
            nameof(Primitives.ReadPrimitive),
            [typeof(Stream), typeof(string).MakeByRefType()]);
        var readBytes = AccessTools.Method(typeof(Primitives),
            nameof(Primitives.ReadPrimitive),
            [typeof(Stream), typeof(byte[]).MakeByRefType()]);

        if (readString == null || readBytes == null)
        {
            log.Error("NetSerializerGuard: could not find NetSerializer read methods, exploit guard NOT applied.");
            return;
        }

        harmony.Patch(readString, prefix: new HarmonyMethod(typeof(NetSerializerGuard), nameof(StringPrefix)));
        harmony.Patch(readBytes, prefix: new HarmonyMethod(typeof(NetSerializerGuard), nameof(BytesPrefix)));

        _applied = true;
        log.Info("NetSerializerGuard: length checks applied to NetSerializer string/byte[] reads.");
    }

    /// <summary>
    /// Runs before NetSerializer reads a string. Peeks at the length prefix, then rewinds the stream so the
    /// original reader sees it untouched.
    /// </summary>
    public static bool StringPrefix(Stream stream)
    {
        if (!stream.CanSeek)
            return true;

        var start = stream.Position;
        Primitives.ReadPrimitive(stream, out uint totalBytes);

        // NetSerializer writes length + 1 so that 0 can mean null; 1 is the empty string.
        if (totalBytes > 1)
        {
            totalBytes -= 1;
            Primitives.ReadPrimitive(stream, out uint totalChars);

            if (totalChars > totalBytes)
                throw new InvalidDataException($"String claims {totalChars} chars from {totalBytes} bytes.");

            CheckRemaining(stream, totalBytes);
        }

        stream.Position = start;
        return true;
    }

    /// <summary>
    /// Runs before NetSerializer reads a byte array; same peek-and-rewind as <see cref="StringPrefix"/>.
    /// </summary>
    public static bool BytesPrefix(Stream stream)
    {
        if (!stream.CanSeek)
            return true;

        var start = stream.Position;
        Primitives.ReadPrimitive(stream, out uint length);

        if (length > 1)
            CheckRemaining(stream, length - 1);

        stream.Position = start;
        return true;
    }

    private static void CheckRemaining(Stream stream, uint length)
    {
        var remaining = stream.Length - stream.Position;
        if (length > remaining)
            throw new InvalidDataException($"Length prefix {length} exceeds remaining {remaining} bytes.");
    }
}
