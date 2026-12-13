using Content.Shared.Eui;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._WW.Roles;

/// <summary>
/// Grants or takes back one of the roster's ranks.
/// </summary>
[Serializable, NetSerializable]
public sealed class FactionRosterSetRankMessage(NetUserId user, int rank, bool grant) : EuiMessageBase
{
    /// <summary>The member.</summary>
    public readonly NetUserId User = user;

    /// <summary>Index into the roster's ranks.</summary>
    public readonly int Rank = rank;

    /// <summary>True to grant, false to take back.</summary>
    public readonly bool Grant = grant;
}
