// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/HelpTicket.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration;

/// <summary>
/// Server → Admin/Mentor: a single ticket was created or its state changed.
/// </summary>
[Serializable, NetSerializable]
public sealed class HelpTicketUpdatedMessage : EntityEventArgs
{
    public HelpTicketInfo Ticket { get; }

    public HelpTicketUpdatedMessage(HelpTicketInfo ticket)
    {
        Ticket = ticket;
    }
}
