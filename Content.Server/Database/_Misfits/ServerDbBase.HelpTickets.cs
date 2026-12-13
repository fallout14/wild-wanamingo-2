// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/Database/ServerDbBase.cs
// Changed for Wild Wanamingo: moved into a partial file; chat message persistence left out.
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Shared._Misfits.Administration;
using Microsoft.EntityFrameworkCore;

namespace Content.Server.Database;

public abstract partial class ServerDbBase
{
    /// <summary>
    /// Appends one help ticket lifecycle event to the audit log.
    /// </summary>
    public async Task AddHelpTicketEventAsync(HelpTicketEvent ticketEvent)
    {
        await using var db = await GetDb();
        db.DbContext.Set<HelpTicketEvent>().Add(ticketEvent);
        await db.DbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Returns a page of help ticket events, newest first, plus the total matching count. Every filter is optional;
    /// name filters are case-insensitive partial matches.
    /// </summary>
    public async Task<(List<HelpTicketEvent> Events, int TotalCount)> GetHelpTicketEventsAsync(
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
        await using var db = await GetDb(cancel);

        var query = db.DbContext.Set<HelpTicketEvent>().AsQueryable();

        if (playerId.HasValue)
            query = query.Where(e => e.PlayerId == playerId.Value);

        if (!string.IsNullOrWhiteSpace(playerName))
        {
            var lower = playerName.ToLower();
            query = query.Where(e => e.PlayerName.ToLower().Contains(lower));
        }

        if (!string.IsNullOrWhiteSpace(adminName))
        {
            var lower = adminName.ToLower();
            query = query.Where(e => e.AdminName != null && e.AdminName.ToLower().Contains(lower));
        }

        if (adminId.HasValue)
            query = query.Where(e => e.AdminId == adminId.Value);

        if (startDate.HasValue)
        {
            var utcStart = startDate.Value.ToUniversalTime();
            query = query.Where(e => e.OccurredAt >= utcStart);
        }

        if (endDate.HasValue)
        {
            var utcEnd = endDate.Value.ToUniversalTime();
            query = query.Where(e => e.OccurredAt <= utcEnd);
        }

        var total = await query.CountAsync(cancel);

        var events = await query
            .OrderByDescending(e => e.OccurredAt)
            .Skip(Math.Max(0, offset))
            .Take(Math.Clamp(limit, 1, 500))
            .ToListAsync(cancel);

        return (events, total);
    }

    /// <summary>
    /// Counts resolved and claimed tickets per staff member and ticket type, plus created and answered totals for
    /// the period.
    /// </summary>
    public async Task<(List<AdminStatEntry> Stats, TicketPeriodSummary Summary)> GetAdminStatisticsAsync(
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancel = default)
    {
        await using var db = await GetDb(cancel);

        var adminQuery = db.DbContext.Set<HelpTicketEvent>()
            .Where(e => e.AdminId != null && e.AdminName != null);
        var allQuery = db.DbContext.Set<HelpTicketEvent>().AsQueryable();

        if (startDate.HasValue)
        {
            var utcStart = startDate.Value.ToUniversalTime();
            adminQuery = adminQuery.Where(e => e.OccurredAt >= utcStart);
            allQuery = allQuery.Where(e => e.OccurredAt >= utcStart);
        }

        if (endDate.HasValue)
        {
            var utcEnd = endDate.Value.ToUniversalTime();
            adminQuery = adminQuery.Where(e => e.OccurredAt <= utcEnd);
            allQuery = allQuery.Where(e => e.OccurredAt <= utcEnd);
        }

        // EF cannot translate a GroupBy with conditional counts, so the rows are grouped in memory.
        var adminEvents = await adminQuery
            .Select(e => new { e.AdminId, e.AdminName, e.EventType, e.TicketType })
            .ToListAsync(cancel);

        var resolved = (int) HelpTicketEventType.Resolved;
        var claimed = (int) HelpTicketEventType.Claimed;
        var stats = adminEvents
            .GroupBy(e => new { e.AdminId, e.AdminName, e.TicketType })
            .Select(g => new AdminStatEntry(
                g.Key.AdminName!,
                g.Key.AdminId!.Value,
                g.Count(e => e.EventType == resolved),
                g.Count(e => e.EventType == claimed),
                (HelpTicketType) g.Key.TicketType))
            .OrderByDescending(s => s.ResolvedCount)
            .ToList();

        var created = (int) HelpTicketEventType.Created;
        var autoResolved = (int) HelpTicketEventType.AutoResolved;
        var summaryEvents = await allQuery
            .Where(e => e.EventType == created || e.EventType == resolved || e.EventType == autoResolved)
            .Select(e => new { e.EventType, e.TicketType })
            .ToListAsync(cancel);

        var ahelp = (int) HelpTicketType.AdminHelp;
        var mhelp = (int) HelpTicketType.MentorHelp;
        var summary = new TicketPeriodSummary
        {
            AdminHelpCreated = summaryEvents.Count(e => e.TicketType == ahelp && e.EventType == created),
            AdminHelpAnswered = summaryEvents.Count(e =>
                e.TicketType == ahelp && (e.EventType == resolved || e.EventType == autoResolved)),
            MentorHelpCreated = summaryEvents.Count(e => e.TicketType == mhelp && e.EventType == created),
            MentorHelpAnswered = summaryEvents.Count(e =>
                e.TicketType == mhelp && (e.EventType == resolved || e.EventType == autoResolved)),
        };

        return (stats, summary);
    }
}
