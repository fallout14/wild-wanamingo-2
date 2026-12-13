using Content.Shared.Eui;
using Robust.Shared.Serialization;

namespace Content.Shared._WW.Roles;

/// <summary>
/// Recruits a nearby player onto the roster's lowest rank.
/// </summary>
[Serializable, NetSerializable]
public sealed class FactionRosterRecruitMessage(NetEntity target) : EuiMessageBase
{
    /// <summary>The player's body.</summary>
    public readonly NetEntity Target = target;
}
