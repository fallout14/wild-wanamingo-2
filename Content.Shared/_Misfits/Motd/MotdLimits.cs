// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/Motd/MotdMessages.cs
using System;
using Lidgren.Network;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Motd;

/// <summary>
/// Limits shared by the Message of the Day messages. The real limits are enforced by the server, these only stop a malformed message from claiming an absurd number of entries.
/// </summary>
internal static class MotdLimits
{
    public const int MaxEntries = 64;
}
