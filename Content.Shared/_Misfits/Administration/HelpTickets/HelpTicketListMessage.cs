// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/HelpTicket.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration;

/// <summary>
/// Server → Admin/Mentor: full list of tickets (sent on first connect or when requested).
/// The <see cref="ListType"/> field identifies which system sent it so client-side systems
/// don’t accidentally process each other’s list and wipe their own caches. (#Misfits Fix)
/// </summary>
[Serializable, NetSerializable]
public sealed class HelpTicketListMessage : EntityEventArgs
{
    public List<HelpTicketInfo> Tickets { get; }

    /// <summary>
    /// Indicates whether this list contains AdminHelp or MentorHelp tickets.
    /// Client handlers filter on this field so they ignore lists from the other system.
    /// </summary>
    public HelpTicketType ListType { get; }

    public HelpTicketListMessage(List<HelpTicketInfo> tickets, HelpTicketType listType)
    {
        Tickets = tickets;
        ListType = listType;
    }
}
