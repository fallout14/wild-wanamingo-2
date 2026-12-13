// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/HelpTicket.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration;

/// <summary>
/// Possible states for a help ticket.
/// </summary>
[Serializable, NetSerializable]
public enum HelpTicketStatus : byte
{
    /// <summary>Player created a ticket; no admin/mentor has claimed it yet.</summary>
    Open,

    /// <summary>An admin/mentor has claimed this ticket.</summary>
    Claimed,

    /// <summary>The ticket has been resolved and closed.</summary>
    Resolved,
}
