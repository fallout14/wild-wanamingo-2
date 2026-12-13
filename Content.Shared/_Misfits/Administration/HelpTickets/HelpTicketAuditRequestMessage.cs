// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/HelpTicket.cs
// Changed for Wild Wanamingo: admin-log panes removed; they need admin log filters WW2 does not have.
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration;

/// <summary>
/// Admin → Server: request audit log entries from the database.
/// Optionally filtered to a specific player, admin, or date range.
/// </summary>
[Serializable, NetSerializable]
public sealed class HelpTicketAuditRequestMessage : EntityEventArgs
{
    /// <summary>When set, only return events for this player. Null returns all players.</summary>
    public Guid? FilterPlayerId { get; init; }
    /// <summary>Maximum number of entries to return (default 100).</summary>
    public int Limit { get; init; } = 100;
    /// <summary>Number of entries to skip for pagination (default 0).</summary>
    public int Offset { get; init; } = 0;

    // #Misfits Add - extended audit log filtering: player name, admin name/id, date range
    /// <summary>Partial player name filter (case-insensitive). Null to ignore.</summary>
    public string? FilterPlayerName { get; init; }
    /// <summary>Partial admin name filter (case-insensitive). Null to ignore.</summary>
    public string? FilterAdminName { get; init; }
    /// <summary>Exact admin ID filter. Null to ignore.</summary>
    public Guid? FilterAdminId { get; init; }
    /// <summary>Start of date range for filtering (UTC). Events must be >= this time.</summary>
    public DateTime? FilterStartDate { get; init; }
    /// <summary>End of date range for filtering (UTC). Events must be <= this time.</summary>
    public DateTime? FilterEndDate { get; init; }
    /// <summary>When true, the server includes admin statistics in the response.</summary>
    public bool IncludeAdminStats { get; init; }
}
