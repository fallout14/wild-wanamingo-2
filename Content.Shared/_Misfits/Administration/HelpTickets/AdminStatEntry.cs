// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/HelpTicket.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration;

/// <summary>
/// Aggregated ticket count statistics for a single admin, split by ticket type (AHELP vs MHELP).
/// </summary>
[Serializable, NetSerializable]
public sealed record AdminStatEntry(
    string AdminName,
    Guid AdminId,
    int ResolvedCount,
    int ClaimedCount,
    HelpTicketType TicketType
);
