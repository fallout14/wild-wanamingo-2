// WW: lets shared code, like the loadout sheet, ask whether a player is whitelisted for a job.
using Content.Shared.Roles;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Shared._WW.Players;

/// <summary>
/// Job whitelists, as known to the server for everyone and to the client for its own player.
/// </summary>
public interface ISharedJobWhitelistManager
{
    /// <summary>
    /// Whether the player may take the job as far as whitelists go. True when whitelists are off or the job has none.
    /// </summary>
    bool IsAllowed(ICommonSession session, ProtoId<JobPrototype> job);
}
