using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._WW.Roles;

/// <summary>
/// One row of the faction roster.
/// </summary>
/// <param name="User">The player.</param>
/// <param name="Name">Last seen account name, or the character's name when on duty.</param>
/// <param name="OnDuty">The job they are playing this round, if it is the faction's.</param>
/// <param name="Held">Which of the roster's ranks they are whitelisted for.</param>
/// <param name="CanChange">Which of those ranks the viewer may grant or take back.</param>
/// <param name="Pin">Their worn rank pin's title, if any.</param>
/// <param name="CanPromotePin">Whether the viewer may move their pin up.</param>
/// <param name="CanDemotePin">Whether the viewer may move their pin down.</param>
[Serializable, NetSerializable]
public sealed record FactionRosterMember(
    NetUserId User,
    string Name,
    string? OnDuty,
    List<bool> Held,
    List<bool> CanChange,
    string? Pin,
    bool CanPromotePin,
    bool CanDemotePin);
