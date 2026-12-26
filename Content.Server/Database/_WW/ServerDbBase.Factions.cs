using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Content.Server.Database;

// Faction rank overrides and job whitelist lookups for the faction roster (_WW/Roles).
public abstract partial class ServerDbBase
{
    /// <summary>
    /// Every rank override set for a player.
    /// </summary>
    public async Task<List<FactionRankOverride>> GetFactionRankOverridesAsync(Guid player, CancellationToken cancel)
    {
        await using var db = await GetDb(cancel);
        return await db.DbContext.Set<FactionRankOverride>()
            .Where(o => o.PlayerId == player)
            .ToListAsync(cancel);
    }

    /// <summary>
    /// Sets (or with a null pin clears) a player's rank override for one pin progression.
    /// </summary>
    public async Task SetFactionRankOverrideAsync(Guid player, string progression, string? pin, bool isCap, string? setBy)
    {
        await using var db = await GetDb();
        var set = db.DbContext.Set<FactionRankOverride>();
        var row = await set.SingleOrDefaultAsync(o => o.PlayerId == player && o.Progression == progression);
        if (pin == null)
        {
            if (row != null)
                set.Remove(row);
        }
        else
        {
            if (row == null)
            {
                row = new FactionRankOverride { PlayerId = player, Progression = progression };
                set.Add(row);
            }

            row.Pin = pin;
            row.IsCap = isCap;
            row.SetBy = setBy;
            row.SetAt = DateTime.UtcNow;
        }

        await db.DbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Every rank a player picked to wear, over all their characters.
    /// </summary>
    public async Task<List<FactionRankPick>> GetFactionRankPicksAsync(Guid player, CancellationToken cancel)
    {
        await using var db = await GetDb(cancel);
        return await db.DbContext.Set<FactionRankPick>()
            .Where(p => p.PlayerId == player)
            .ToListAsync(cancel);
    }

    /// <summary>
    /// Saves the rank a player picked for one character slot and pin progression.
    /// </summary>
    public async Task SetFactionRankPickAsync(Guid player, int slot, string progression, string pin)
    {
        await using var db = await GetDb();
        var set = db.DbContext.Set<FactionRankPick>();
        var row = await set.SingleOrDefaultAsync(p =>
            p.PlayerId == player && p.Slot == slot && p.Progression == progression);
        if (row == null)
        {
            row = new FactionRankPick { PlayerId = player, Slot = slot, Progression = progression };
            set.Add(row);
        }

        row.Pin = pin;
        await db.DbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Everyone whitelisted for any of these jobs, with their last seen name, for the faction roster.
    /// </summary>
    public async Task<List<(Guid Player, string Name, string Job)>> GetJobWhitelistHoldersAsync(
        IReadOnlyCollection<string> jobs,
        CancellationToken cancel)
    {
        await using var db = await GetDb(cancel);
        var rows = await db.DbContext.RoleWhitelists
            .Where(w => jobs.Contains(w.RoleId))
            .Join(db.DbContext.Player, w => w.PlayerUserId, p => p.UserId,
                (w, p) => new { w.PlayerUserId, p.LastSeenUserName, w.RoleId })
            .ToListAsync(cancel);
        return rows.Select(r => (r.PlayerUserId, r.LastSeenUserName, r.RoleId)).ToList();
    }
}
