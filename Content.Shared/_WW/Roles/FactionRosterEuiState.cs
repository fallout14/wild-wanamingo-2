using Content.Shared.Eui;
using Robust.Shared.Serialization;

namespace Content.Shared._WW.Roles;

/// <summary>
/// Everything the faction roster window shows.
/// </summary>
[Serializable, NetSerializable]
public sealed class FactionRosterEuiState(
    string title,
    List<string> ranks,
    List<FactionRosterMember> members,
    List<FactionRosterCandidate> candidates,
    bool loading,
    string? status) : EuiStateBase
{
    /// <summary>The window's title.</summary>
    public readonly string Title = title;

    /// <summary>The ranks' job names, lowest first.</summary>
    public readonly List<string> Ranks = ranks;

    /// <summary>The roster's rows.</summary>
    public readonly List<FactionRosterMember> Members = members;

    /// <summary>Nearby players who can be recruited.</summary>
    public readonly List<FactionRosterCandidate> Candidates = candidates;

    /// <summary>True while the whitelist list is loading from the database.</summary>
    public readonly bool Loading = loading;

    /// <summary>The result of the viewer's last action, if any.</summary>
    public readonly string? Status = status;
}
