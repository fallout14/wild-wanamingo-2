// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/HelpTicket.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration;

/// <summary>
/// Admin/Mentor → Server: request to resolve (close) a ticket.
/// </summary>
[Serializable, NetSerializable]
public sealed class HelpTicketResolveMessage : EntityEventArgs
{
    public int TicketId { get; }
    public HelpTicketType Type { get; }

    public HelpTicketResolveMessage(int ticketId, HelpTicketType type)
    {
        TicketId = ticketId;
        Type = type;
    }
}
