// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/HelpTicket.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration;

[Serializable, NetSerializable]
public sealed class TicketPeriodSummary
{
    /// <summary>Total AHELP tickets created in the period.</summary>
    public int AdminHelpCreated { get; init; }
    /// <summary>Total AHELP tickets resolved or auto-resolved in the period.</summary>
    public int AdminHelpAnswered { get; init; }
    /// <summary>Total MHELP tickets created in the period.</summary>
    public int MentorHelpCreated { get; init; }
    /// <summary>Total MHELP tickets resolved or auto-resolved in the period.</summary>
    public int MentorHelpAnswered { get; init; }
}
