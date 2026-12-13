// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/HelpTicket.cs
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration;

/// <summary>
/// Lightweight snapshot of a ticket's state, sent to admin/mentor clients.
/// </summary>
[Serializable, NetSerializable]
public sealed class HelpTicketInfo
{
    public int TicketId { get; set; }
    public NetUserId PlayerId { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public HelpTicketStatus Status { get; set; }
    public HelpTicketType Type { get; set; }
    public string? ClaimedByName { get; set; }
    public NetUserId? ClaimedById { get; set; }
    public string? ResolvedByName { get; set; }
    public NetUserId? ResolvedById { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}
