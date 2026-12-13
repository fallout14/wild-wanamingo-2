// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/HelpTicket.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration;

/// <summary>
/// The type of lifecycle change that was recorded for a ticket in the persistent audit log.
/// </summary>
[Serializable, NetSerializable]
public enum HelpTicketEventType
{
    /// <summary>A player sent their first message and created the ticket.</summary>
    Created,
    /// <summary>An admin/mentor claimed the ticket.</summary>
    Claimed,
    /// <summary>An admin/mentor released the claim, returning the ticket to Open.</summary>
    Unclaimed,
    /// <summary>An admin/mentor marked the ticket as resolved.</summary>
    Resolved,
    /// <summary>An admin/mentor reopened a previously resolved ticket.</summary>
    Reopened,
    /// <summary>The ticket was auto-resolved because the player disconnected.</summary>
    AutoResolved,
}
