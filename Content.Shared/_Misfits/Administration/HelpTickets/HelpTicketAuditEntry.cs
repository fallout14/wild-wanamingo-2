// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/HelpTicket.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration;

/// <summary>
/// One persistent audit log entry returned from the database.
/// </summary>
[Serializable, NetSerializable]
public sealed class HelpTicketAuditEntry
{
    /// <summary>Database event row ID.</summary>
    public int EventId { get; init; }
    /// <summary>The player who created/owns the ticket.</summary>
    public Guid PlayerId { get; init; }
    public string PlayerName { get; init; } = string.Empty;
    /// <summary>In-round sequential ticket number (1, 2, 3…).</summary>
    public int TicketId { get; init; }
    public HelpTicketType TicketType { get; init; }
    public HelpTicketEventType EventType { get; init; }
    /// <summary>Null when created by the player or auto-resolved by the system.</summary>
    public string? AdminName { get; init; }
    public Guid? AdminId { get; init; }
    public DateTime OccurredAt { get; init; }
}
