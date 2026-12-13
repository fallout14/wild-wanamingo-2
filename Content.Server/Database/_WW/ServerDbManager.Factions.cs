using System.Threading;
using System.Threading.Tasks;

namespace Content.Server.Database;

public partial interface IServerDbManager
{
    /// <summary>
    /// Every faction rank override set for a player.
    /// </summary>
    Task<List<FactionRankOverride>> GetFactionRankOverridesAsync(Guid player, CancellationToken cancel = default);

    /// <summary>
    /// Sets (or with a null pin clears) a player's rank override for one pin progression.
    /// </summary>
    Task SetFactionRankOverrideAsync(Guid player, string progression, string? pin, bool isCap, string? setBy);

    /// <summary>
    /// Everyone whitelisted for any of these jobs, with their last seen name.
    /// </summary>
    Task<List<(Guid Player, string Name, string Job)>> GetJobWhitelistHoldersAsync(
        IReadOnlyCollection<string> jobs,
        CancellationToken cancel = default);
}

public sealed partial class ServerDbManager
{
    /// <inheritdoc/>
    public Task<List<FactionRankOverride>> GetFactionRankOverridesAsync(Guid player, CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetFactionRankOverridesAsync(player, cancel));
    }

    /// <inheritdoc/>
    public Task SetFactionRankOverrideAsync(Guid player, string progression, string? pin, bool isCap, string? setBy)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.SetFactionRankOverrideAsync(player, progression, pin, isCap, setBy));
    }

    /// <inheritdoc/>
    public Task<List<(Guid Player, string Name, string Job)>> GetJobWhitelistHoldersAsync(
        IReadOnlyCollection<string> jobs,
        CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetJobWhitelistHoldersAsync(jobs, cancel));
    }
}
