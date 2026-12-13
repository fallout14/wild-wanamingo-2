// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/Administration/Systems/BwoinkSystem.cs
// Changed for Wild Wanamingo: the template keeps this inside BwoinkSystem. It is lifted out here so Wizden's
// BwoinkSystem only calls OnBwoinkMessage. Mentor help, chat persistence and the admin-log panes are left out.
using System.Linq;
using System.Threading.Tasks;
using Content.Server.Administration;
using Content.Server.Administration.Logs;
using Content.Server.Administration.Managers;
using Content.Server.Chat.Managers;
using Content.Server.Database;
using Content.Shared._Misfits.Administration;
using Content.Shared._WW.CCVar;
using Content.Shared.Administration;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Timing;
using Robust.Shared.Utility;
using static Content.Shared.Administration.SharedBwoinkSystem;

namespace Content.Server._Misfits.Administration.HelpTickets;

/// <summary>
/// Wraps AHelp conversations in tickets that staff claim and resolve. Tickets live for the round; every lifecycle
/// change is also written to the help_ticket_event table for the audit log window.
/// </summary>
public sealed partial class HelpTicketSystem : EntitySystem
{
    [Dependency] private IAdminManager _adminManager = default!;
    [Dependency] private IAdminLogManager _adminLog = default!;
    [Dependency] private IChatManager _chatManager = default!;
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _playerManager = default!;
    [Dependency] private IServerDbManager _dbManager = default!;

    /// <summary>
    /// Largest page the audit window may ask for.
    /// </summary>
    private const int MaxAuditPage = 500;

    private int _nextTicketId = 1;
    private readonly Dictionary<NetUserId, HelpTicketInfo> _tickets = new();
    private readonly Dictionary<NetUserId, TimeSpan> _cooldowns = new();
    private TimeSpan _nextReminder;

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
        SubscribeNetworkEvent<HelpTicketClaimMessage>(OnClaim);
        SubscribeNetworkEvent<HelpTicketResolveMessage>(OnResolve);
        SubscribeNetworkEvent<HelpTicketUnclaimMessage>(OnUnclaim);
        SubscribeNetworkEvent<HelpTicketReopenMessage>(OnReopen);
        SubscribeNetworkEvent<HelpTicketRequestListMessage>(OnRequestList);
        SubscribeNetworkEvent<HelpTicketAuditRequestMessage>(OnAuditRequest);

        _playerManager.PlayerStatusChanged += OnPlayerStatusChanged;
        _adminManager.OnPermsChanged += OnAdminPermsChanged;
    }

    /// <inheritdoc/>
    public override void Shutdown()
    {
        base.Shutdown();
        _playerManager.PlayerStatusChanged -= OnPlayerStatusChanged;
        _adminManager.OnPermsChanged -= OnAdminPermsChanged;
    }

    /// <inheritdoc/>
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var interval = _config.GetCVar(WWCVars.AHelpTicketReminderSeconds);
        if (interval <= 0 || _timing.RealTime < _nextReminder)
            return;

        _nextReminder = _timing.RealTime + TimeSpan.FromSeconds(interval);
        var openCount = _tickets.Values.Count(t => t.Status == HelpTicketStatus.Open);
        if (openCount > 0)
        {
            _chatManager.SendAdminAnnouncement(Loc.GetString("ticket-system-reminder-ahelp", ("count", openCount)),
                flagWhitelist: AdminFlags.Adminhelp);
        }
    }

    /// <summary>
    /// Called by BwoinkSystem for every authorised AHelp message, before it is relayed. Opens a ticket when a player
    /// writes in, and claims it for the first staff member who replies.
    /// </summary>
    /// <param name="channel">The player whose AHelp conversation this is.</param>
    /// <param name="sender">Who sent the message.</param>
    /// <param name="senderIsStaff">Whether the sender has the Adminhelp flag.</param>
    /// <returns>False while the player is on their post-resolution cooldown; the message is then dropped.</returns>
    public bool OnBwoinkMessage(NetUserId channel, ICommonSession sender, bool senderIsStaff)
    {
        if (!senderIsStaff)
        {
            if (_cooldowns.TryGetValue(channel, out var cooldownEnd) && _timing.RealTime < cooldownEnd)
            {
                SendPlayerSystemMessage(channel, Loc.GetString("ticket-system-cooldown-blocked"));
                return false;
            }

            EnsureTicket(channel, sender.Name);
            return true;
        }

        // Staff writing to a player with no ticket: open one already claimed by them.
        if (!_tickets.ContainsKey(channel))
        {
            var targetName = _playerManager.TryGetSessionById(channel, out var target)
                ? target.Name
                : channel.ToString();
            EnsureTicket(channel, targetName);
        }

        if (_tickets.TryGetValue(channel, out var ticket) && ticket.Status == HelpTicketStatus.Open)
        {
            ticket.Status = HelpTicketStatus.Claimed;
            ticket.ClaimedByName = sender.Name;
            ticket.ClaimedById = sender.UserId;
            BroadcastTicketUpdate(ticket);
            LogTicketEvent(ticket, "claimed on first reply", sender.Name, LogImpact.Low);
            PersistTicketEvent(ticket, HelpTicketEventType.Claimed, sender.Name, sender.UserId.UserId);
        }

        return true;
    }

    private void OnRoundRestart(RoundRestartCleanupEvent ev)
    {
        _tickets.Clear();
        _cooldowns.Clear();
        _nextTicketId = 1;
    }

    private void OnPlayerStatusChanged(object? sender, SessionStatusEventArgs e)
    {
        if (e.NewStatus != SessionStatus.Disconnected
            || !_tickets.TryGetValue(e.Session.UserId, out var ticket)
            || ticket.Status == HelpTicketStatus.Resolved)
        {
            return;
        }

        ticket.Status = HelpTicketStatus.Resolved;
        ticket.ResolvedByName = Loc.GetString("ticket-system-resolver-system");
        ticket.ResolvedById = null;
        ticket.ResolvedAt = DateTime.UtcNow;
        BroadcastTicketUpdate(ticket);
        LogTicketEvent(ticket, "auto-resolved on disconnect", "System", LogImpact.Medium);
        PersistTicketEvent(ticket, HelpTicketEventType.AutoResolved);
    }

    private void OnAdminPermsChanged(AdminPermsChangedEventArgs args)
    {
        if (!IsStaff(args.Player) || _tickets.Count == 0)
            return;

        RaiseNetworkEvent(new HelpTicketListMessage(_tickets.Values.ToList(), HelpTicketType.AdminHelp),
            args.Player.Channel);
    }

    private void EnsureTicket(NetUserId playerId, string playerName)
    {
        // An open or claimed ticket keeps collecting messages; a resolved one is replaced by a fresh ticket.
        if (_tickets.TryGetValue(playerId, out var existing) && existing.Status != HelpTicketStatus.Resolved)
            return;

        var ticket = new HelpTicketInfo
        {
            TicketId = _nextTicketId++,
            PlayerId = playerId,
            PlayerName = playerName,
            Status = HelpTicketStatus.Open,
            Type = HelpTicketType.AdminHelp,
            CreatedAt = DateTime.UtcNow,
        };
        _tickets[playerId] = ticket;
        BroadcastTicketUpdate(ticket);
        SendTicketSystemMessage(playerId,
            Loc.GetString("ticket-system-created", ("id", ticket.TicketId), ("player", playerName), ("type", "AHELP")));
        LogTicketEvent(ticket, existing == null ? "created" : "created after an earlier one was resolved",
            playerName, LogImpact.Low);
        PersistTicketEvent(ticket, HelpTicketEventType.Created);
    }

    private void OnClaim(HelpTicketClaimMessage msg, EntitySessionEventArgs args)
    {
        if (!TryGetStaffTicket(msg.Type, msg.TicketId, args.SenderSession, out var ticket)
            || ticket.Status == HelpTicketStatus.Resolved)
        {
            return;
        }

        ticket.Status = HelpTicketStatus.Claimed;
        ticket.ClaimedByName = args.SenderSession.Name;
        ticket.ClaimedById = args.SenderSession.UserId;
        BroadcastTicketUpdate(ticket);
        LogTicketEvent(ticket, "claimed", args.SenderSession.Name, LogImpact.Low);
        PersistTicketEvent(ticket, HelpTicketEventType.Claimed, args.SenderSession.Name,
            args.SenderSession.UserId.UserId);
    }

    private void OnResolve(HelpTicketResolveMessage msg, EntitySessionEventArgs args)
    {
        if (!TryGetStaffTicket(msg.Type, msg.TicketId, args.SenderSession, out var ticket)
            || ticket.Status == HelpTicketStatus.Resolved)
        {
            return;
        }

        ticket.Status = HelpTicketStatus.Resolved;
        ticket.ResolvedByName = args.SenderSession.Name;
        ticket.ResolvedById = args.SenderSession.UserId;
        ticket.ResolvedAt = DateTime.UtcNow;
        BroadcastTicketUpdate(ticket);

        var cooldown = _config.GetCVar(WWCVars.AHelpTicketCooldownSeconds);
        if (cooldown > 0)
            _cooldowns[ticket.PlayerId] = _timing.RealTime + TimeSpan.FromSeconds(cooldown);

        SendPlayerSystemMessage(ticket.PlayerId, Loc.GetString("ticket-system-resolved-with-cooldown"));
        var age = (DateTime.UtcNow - ticket.CreatedAt).TotalMinutes;
        LogTicketEvent(ticket, $"resolved ({age:F1}m after it was opened)", args.SenderSession.Name,
            LogImpact.Medium);
        PersistTicketEvent(ticket, HelpTicketEventType.Resolved, args.SenderSession.Name,
            args.SenderSession.UserId.UserId);
    }

    private void OnUnclaim(HelpTicketUnclaimMessage msg, EntitySessionEventArgs args)
    {
        if (!TryGetStaffTicket(msg.Type, msg.TicketId, args.SenderSession, out var ticket)
            || ticket.Status != HelpTicketStatus.Claimed)
        {
            return;
        }

        ticket.Status = HelpTicketStatus.Open;
        ticket.ClaimedByName = null;
        ticket.ClaimedById = null;
        BroadcastTicketUpdate(ticket);
        LogTicketEvent(ticket, "unclaimed", args.SenderSession.Name, LogImpact.Low);
        PersistTicketEvent(ticket, HelpTicketEventType.Unclaimed, args.SenderSession.Name,
            args.SenderSession.UserId.UserId);
    }

    private void OnReopen(HelpTicketReopenMessage msg, EntitySessionEventArgs args)
    {
        if (!TryGetStaffTicket(msg.Type, msg.TicketId, args.SenderSession, out var ticket)
            || ticket.Status != HelpTicketStatus.Resolved)
        {
            return;
        }

        ticket.Status = HelpTicketStatus.Open;
        ticket.ClaimedByName = null;
        ticket.ClaimedById = null;
        ticket.ResolvedByName = null;
        ticket.ResolvedById = null;
        ticket.ResolvedAt = null;
        BroadcastTicketUpdate(ticket);
        _cooldowns.Remove(ticket.PlayerId);
        LogTicketEvent(ticket, "reopened", args.SenderSession.Name, LogImpact.Medium);
        PersistTicketEvent(ticket, HelpTicketEventType.Reopened, args.SenderSession.Name,
            args.SenderSession.UserId.UserId);
    }

    private void OnRequestList(HelpTicketRequestListMessage msg, EntitySessionEventArgs args)
    {
        if (msg.Type != HelpTicketType.AdminHelp || !IsStaff(args.SenderSession))
            return;

        RaiseNetworkEvent(new HelpTicketListMessage(_tickets.Values.ToList(), HelpTicketType.AdminHelp),
            args.SenderSession.Channel);
    }

    private async void OnAuditRequest(HelpTicketAuditRequestMessage msg, EntitySessionEventArgs args)
    {
        var session = args.SenderSession;
        if (!IsStaff(session))
            return;

        var playerFilter = msg.FilterPlayerName ?? msg.FilterPlayerId?.ToString();
        _adminLog.Add(LogType.AdminMessage, LogImpact.Low,
            $"{session:actor} viewed the help ticket audit log (player {playerFilter}, admin {msg.FilterAdminName})");

        HelpTicketAuditResponseMessage response;
        try
        {
            response = await BuildAuditResponse(msg);
        }
        catch (System.Data.Common.DbException e)
        {
            Log.Error($"Help ticket audit query failed for {session.Name}: {e}");
            return;
        }
        catch (InvalidOperationException e)
        {
            Log.Error($"Help ticket audit query failed for {session.Name}: {e}");
            return;
        }

        if (session.Status == SessionStatus.Disconnected)
            return;

        RaiseNetworkEvent(response, session.Channel);
    }

    private async Task<HelpTicketAuditResponseMessage> BuildAuditResponse(HelpTicketAuditRequestMessage msg)
    {
        var offset = Math.Max(0, msg.Offset);
        var (events, total) = await _dbManager.GetHelpTicketEventsAsync(
            msg.FilterPlayerId,
            Math.Clamp(msg.Limit, 1, MaxAuditPage),
            offset,
            msg.FilterPlayerName,
            msg.FilterAdminName,
            msg.FilterAdminId,
            msg.FilterStartDate,
            msg.FilterEndDate);

        var entries = events.Select(e => new HelpTicketAuditEntry
        {
            EventId = e.Id,
            PlayerId = e.PlayerId,
            PlayerName = e.PlayerName,
            TicketId = e.TicketId,
            TicketType = (HelpTicketType) e.TicketType,
            EventType = (HelpTicketEventType) e.EventType,
            AdminName = e.AdminName,
            AdminId = e.AdminId,
            OccurredAt = e.OccurredAt,
        }).ToList();

        List<AdminStatEntry>? stats = null;
        TicketPeriodSummary? summary = null;
        if (msg.IncludeAdminStats)
            (stats, summary) = await _dbManager.GetAdminStatisticsAsync(msg.FilterStartDate, msg.FilterEndDate);

        return new HelpTicketAuditResponseMessage
        {
            Entries = entries,
            TotalCount = total,
            Offset = offset,
            AdminStats = stats,
            PeriodSummary = summary,
        };
    }

    private bool TryGetStaffTicket(HelpTicketType type, int ticketId, ICommonSession session,
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out HelpTicketInfo? ticket)
    {
        ticket = null;
        if (type != HelpTicketType.AdminHelp || !IsStaff(session))
            return false;

        ticket = _tickets.Values.FirstOrDefault(t => t.TicketId == ticketId);
        return ticket != null;
    }

    private bool IsStaff(ICommonSession session)
    {
        return _adminManager.GetAdminData(session)?.HasFlag(AdminFlags.Adminhelp) ?? false;
    }

    private IEnumerable<INetChannel> StaffChannels()
    {
        return _adminManager.ActiveAdmins.Where(IsStaff).Select(p => p.Channel);
    }

    private void BroadcastTicketUpdate(HelpTicketInfo ticket)
    {
        var msg = new HelpTicketUpdatedMessage(ticket);
        foreach (var channel in StaffChannels())
        {
            RaiseNetworkEvent(msg, channel);
        }
    }

    /// <summary>
    /// Posts a system line into the player's AHelp channel for staff only, and into admin chat.
    /// </summary>
    private void SendTicketSystemMessage(NetUserId playerId, string text)
    {
        var sysMsg = new BwoinkTextMessage(playerId, SystemUserId,
            $"[color=cyan]{FormattedMessage.EscapeText(text)}[/color]", playSound: false);

        foreach (var channel in StaffChannels())
        {
            RaiseNetworkEvent(sysMsg, channel);
        }

        _chatManager.SendAdminAnnouncement(text, flagWhitelist: AdminFlags.Adminhelp);
    }

    /// <summary>
    /// Posts a system line into the player's own AHelp window only.
    /// </summary>
    private void SendPlayerSystemMessage(NetUserId playerId, string text)
    {
        if (!_playerManager.TryGetSessionById(playerId, out var session))
            return;

        var msg = new BwoinkTextMessage(playerId, SystemUserId,
            $"[color=yellow]{FormattedMessage.EscapeText(text)}[/color]", playSound: false);
        RaiseNetworkEvent(msg, session.Channel);
    }

    private void LogTicketEvent(HelpTicketInfo ticket, string action, string actorName, LogImpact impact)
    {
        _adminLog.Add(LogType.AdminMessage, impact,
            $"AHELP ticket #{ticket.TicketId} {action} | player={ticket.PlayerName} ({ticket.PlayerId}) "
            + $"| actor={actorName} | status={ticket.Status}");
    }

    /// <summary>
    /// Writes one lifecycle row to the audit table without blocking the game thread.
    /// </summary>
    private void PersistTicketEvent(HelpTicketInfo ticket, HelpTicketEventType eventType, string? adminName = null,
        Guid? adminId = null)
    {
        var record = new HelpTicketEvent
        {
            PlayerId = ticket.PlayerId.UserId,
            PlayerName = ticket.PlayerName,
            TicketId = ticket.TicketId,
            TicketType = (int) ticket.Type,
            EventType = (int) eventType,
            AdminName = adminName,
            AdminId = adminId,
            OccurredAt = DateTime.UtcNow,
        };

        var ticketId = ticket.TicketId;
        _dbManager.AddHelpTicketEventAsync(record).ContinueWith(t =>
        {
            if (t.IsFaulted)
                Log.Error($"Failed to save {eventType} for help ticket #{ticketId}: {t.Exception}");
        }, TaskScheduler.Default);
    }
}
