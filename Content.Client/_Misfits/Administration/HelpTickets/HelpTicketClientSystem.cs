// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Client/Administration/Systems/BwoinkSystem.cs
// Changed for Wild Wanamingo: the template keeps this cache inside the client BwoinkSystem; it is its own system here.
using Content.Shared._Misfits.Administration;
using Robust.Shared.Network;

namespace Content.Client._Misfits.Administration.HelpTickets;

/// <summary>
/// Keeps this round's AHelp tickets for staff clients, forwards Claim/Resolve/etc. to the server and relays audit
/// log replies to the audit window.
/// </summary>
public sealed partial class HelpTicketClientSystem : EntitySystem
{
    private readonly Dictionary<NetUserId, HelpTicketInfo> _tickets = new();

    /// <summary>
    /// Raised whenever the ticket cache changes.
    /// </summary>
    public event Action? TicketsChanged;

    /// <summary>
    /// Raised when an audit log page arrives.
    /// </summary>
    public event Action<HelpTicketAuditResponseMessage>? AuditLogReceived;

    /// <summary>
    /// All known tickets, keyed by the player who opened them.
    /// </summary>
    public IReadOnlyDictionary<NetUserId, HelpTicketInfo> Tickets => _tickets;

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<HelpTicketListMessage>(OnList);
        SubscribeNetworkEvent<HelpTicketUpdatedMessage>(OnUpdated);
        SubscribeNetworkEvent<HelpTicketAuditResponseMessage>(OnAudit);
    }

    /// <summary>
    /// The ticket for a player, if they have one this round.
    /// </summary>
    public HelpTicketInfo? GetTicket(NetUserId player)
    {
        return _tickets.GetValueOrDefault(player);
    }

    /// <summary>
    /// Asks the server for the current ticket list.
    /// </summary>
    public void RequestList()
    {
        RaiseNetworkEvent(new HelpTicketRequestListMessage(HelpTicketType.AdminHelp));
    }

    /// <summary>
    /// Claims a ticket.
    /// </summary>
    public void Claim(int ticketId)
    {
        RaiseNetworkEvent(new HelpTicketClaimMessage(ticketId, HelpTicketType.AdminHelp));
    }

    /// <summary>
    /// Releases a claimed ticket back to open.
    /// </summary>
    public void Unclaim(int ticketId)
    {
        RaiseNetworkEvent(new HelpTicketUnclaimMessage(ticketId, HelpTicketType.AdminHelp));
    }

    /// <summary>
    /// Resolves a ticket.
    /// </summary>
    public void Resolve(int ticketId)
    {
        RaiseNetworkEvent(new HelpTicketResolveMessage(ticketId, HelpTicketType.AdminHelp));
    }

    /// <summary>
    /// Reopens a resolved ticket.
    /// </summary>
    public void Reopen(int ticketId)
    {
        RaiseNetworkEvent(new HelpTicketReopenMessage(ticketId, HelpTicketType.AdminHelp));
    }

    /// <summary>
    /// Requests one page of the persistent audit log.
    /// </summary>
    public void RequestAuditLog(HelpTicketAuditRequestMessage request)
    {
        RaiseNetworkEvent(request);
    }

    private void OnList(HelpTicketListMessage msg)
    {
        if (msg.ListType != HelpTicketType.AdminHelp)
            return;

        _tickets.Clear();
        foreach (var ticket in msg.Tickets)
        {
            _tickets[ticket.PlayerId] = ticket;
        }

        TicketsChanged?.Invoke();
    }

    private void OnUpdated(HelpTicketUpdatedMessage msg)
    {
        if (msg.Ticket.Type != HelpTicketType.AdminHelp)
            return;

        _tickets[msg.Ticket.PlayerId] = msg.Ticket;
        TicketsChanged?.Invoke();
    }

    private void OnAudit(HelpTicketAuditResponseMessage msg)
    {
        AuditLogReceived?.Invoke(msg);
    }
}
