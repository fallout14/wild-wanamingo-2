// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/HelpTicket.cs
// Changed for Wild Wanamingo: admin-log panes removed; they need admin log filters WW2 does not have.
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration;

/// <summary>
/// Server → Admin: audit log entries retrieved from the database.
/// </summary>
[Serializable, NetSerializable]
public sealed class HelpTicketAuditResponseMessage : EntityEventArgs
{
    public List<HelpTicketAuditEntry> Entries { get; init; } = new();
    /// <summary>Total matching row count (for pagination).</summary>
    public int TotalCount { get; init; }
    /// <summary>Offset that was used to produce this page.</summary>
    public int Offset { get; init; }

    // #Misfits Add - optional admin statistics when requested by the client
    /// <summary>Admin statistics (resolved/claimed counts) for the filtered period. Null if not requested.</summary>
    public List<AdminStatEntry>? AdminStats { get; init; }

    // #Misfits Add - overall ticket counts for the period (created/answered per type) for the summary row
    /// <summary>Period-wide ticket totals. Null if stats were not requested.</summary>
    public TicketPeriodSummary? PeriodSummary { get; init; }
}
