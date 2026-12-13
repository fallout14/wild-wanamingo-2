// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/Motd/MotdMessages.cs
using System;
using Lidgren.Network;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Motd;

/// <summary>
/// What an admin is asking the server to do with the Message of the Day from the window.
/// </summary>
public enum MotdEditAction : byte
{
    /// <summary>
    /// Asks the server to send the current message, pictures and poll so the editor can show them.
    /// </summary>
    RequestState,

    /// <summary>
    /// Replaces the message, the pictures and the poll with the sent values. An empty question removes the poll.
    /// </summary>
    Save,

    /// <summary>
    /// Removes the poll, leaving the message and pictures untouched.
    /// </summary>
    ClearPoll,
}
