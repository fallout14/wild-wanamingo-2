// WW: answers shared code's job whitelist questions on the client.
using Content.Shared._WW.Players;
using Content.Shared.Roles;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

// ReSharper disable once CheckNamespace
namespace Content.Client.Players.PlayTimeTracking;

/// <summary>
/// WW: the client only knows its own player's job whitelists.
/// </summary>
public sealed partial class JobRequirementsManager : ISharedJobWhitelistManager
{
    /// <inheritdoc/>
    public bool IsAllowed(ICommonSession session, ProtoId<JobPrototype> job)
    {
        return session == _playerManager.LocalSession
            && _prototypes.TryIndex(job, out var prototype)
            && CheckWhitelist(prototype, out _);
    }
}
