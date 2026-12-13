using Content.Shared.Eui;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._WW.Roles;

/// <summary>
/// Moves a member's rank pin one step.
/// </summary>
[Serializable, NetSerializable]
public sealed class FactionRosterPinMessage(NetUserId user, bool promote) : EuiMessageBase
{
    /// <summary>The member.</summary>
    public readonly NetUserId User = user;

    /// <summary>True to promote, false to demote.</summary>
    public readonly bool Promote = promote;
}
