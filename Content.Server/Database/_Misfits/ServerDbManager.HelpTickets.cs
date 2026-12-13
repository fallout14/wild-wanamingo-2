// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/Database/ServerDbManager.cs
// Changed for Wild Wanamingo: moved into partial files; chat message persistence left out.
using System.Threading;
using System.Threading.Tasks;
using Content.Shared._Misfits.Administration;

namespace Content.Server.Database;

public partial interface IServerDbManager
{
    /// <summary>
    /// Appends one help ticket lifecycle event to the audit log.
    /// </summary>
    Task AddHelpTicketEventAsync(HelpTicketEvent ticketEvent);

    /// <summary>
    /// Returns a page of help ticket events, newest first, plus the total matching count.
    /// </summary>
    Task<(List<HelpTicketEvent> Events, int TotalCount)> GetHelpTicketEventsAsync(
        Guid? playerId = null,
        int limit = 100,
        int offset = 0,
        string? playerName = null,
        string? adminName = null,
        Guid? adminId = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancel = default);

    /// <summary>
    /// Resolved and claimed counts per staff member and ticket type, plus totals for the period.
    /// </summary>
    Task<(List<AdminStatEntry> Stats, TicketPeriodSummary Summary)> GetAdminStatisticsAsync(
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancel = default);
}

public sealed partial class ServerDbManager
{
    /// <inheritdoc/>
    public Task AddHelpTicketEventAsync(HelpTicketEvent ticketEvent)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.AddHelpTicketEventAsync(ticketEvent));
    }

    /// <inheritdoc/>
    public Task<(List<HelpTicketEvent> Events, int TotalCount)> GetHelpTicketEventsAsync(
        Guid? playerId = null,
        int limit = 100,
        int offset = 0,
        string? playerName = null,
        string? adminName = null,
        Guid? adminId = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetHelpTicketEventsAsync(
            playerId, limit, offset, playerName, adminName, adminId, startDate, endDate, cancel));
    }

    /// <inheritdoc/>
    public Task<(List<AdminStatEntry> Stats, TicketPeriodSummary Summary)> GetAdminStatisticsAsync(
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetAdminStatisticsAsync(startDate, endDate, cancel));
    }
}
