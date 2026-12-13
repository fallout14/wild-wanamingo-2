// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Administration/HelpTicket.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Administration;

/// <summary>
/// Whether this is an admin-help or mentor-help ticket.
/// </summary>
[Serializable, NetSerializable]
public enum HelpTicketType : byte
{
    AdminHelp,
    MentorHelp,
}
