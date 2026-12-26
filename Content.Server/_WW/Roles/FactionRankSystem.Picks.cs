// WW: rank picker, rebuilt from fallout14-template's FactionRankSystem
// (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/FactionRank/FactionRankSystem.cs.
using System.Linq;
using System.Threading.Tasks;
using Content.Server.Database;
using Content.Shared._Misfits.NCRRankPin;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server._WW.Roles;

/// <summary>
/// The ranks players picked in the lobby: which of their unlocked pins each character wears.
/// </summary>
public sealed partial class FactionRankSystem
{
    private readonly Dictionary<NetUserId, Dictionary<(int Slot, string Progression), string>> _picks = new();

    private async Task LoadPicks(NetUserId user)
    {
        var rows = await _db.GetFactionRankPicksAsync(user.UserId);
        _picks[user] = rows.ToDictionary(r => (r.Slot, r.Progression), r => r.Pin);
    }

    /// <summary>
    /// The threshold a character wears given the highest it may: the player's pick, or that highest one when they
    /// haven't picked or may no longer wear their pick.
    /// </summary>
    public int GetHeld(NCRRankPinProgressionPrototype progression, NetUserId user, int? slot, int highest)
    {
        if (slot is not { } s
            || !_picks.TryGetValue(user, out var picks)
            || !picks.TryGetValue((s, progression.ID), out var pin))
        {
            return highest;
        }

        var index = progression.Thresholds.FindIndex(t => t.Entity.Id == pin);
        return index < 0 ? highest : Math.Min(index, highest);
    }

    /// <summary>
    /// Saves which pin a character wears from its next spawn. Refused (false) for a pin above
    /// <paramref name="highest"/> or outside the progression.
    /// </summary>
    public bool TrySetPick(NCRRankPinProgressionPrototype progression, NetUserId user, int slot, string pin, int highest)
    {
        var index = progression.Thresholds.FindIndex(t => t.Entity.Id == pin);
        if (index < 0 || index > highest)
            return false;

        SavePick(user, slot, progression.ID, pin);
        return true;
    }

    private void SavePick(NetUserId user, int slot, string progression, string pin)
    {
        var picks = _picks.GetOrNew(user);
        if (picks.GetValueOrDefault((slot, progression)) == pin)
            return;

        picks[(slot, progression)] = pin;
        _ = _db.SetFactionRankPickAsync(user.UserId, slot, progression, pin);
    }

    private void RaisePicks(NetUserId user, string progressionId, EntProtoId granted)
    {
        if (!_picks.TryGetValue(user, out var picks)
            || !_proto.TryIndex<NCRRankPinProgressionPrototype>(progressionId, out var progression))
        {
            return;
        }

        var target = progression.Thresholds.FindIndex(t => t.Entity == granted);
        foreach (var ((slot, id), pin) in picks.ToList())
        {
            if (id == progressionId && progression.Thresholds.FindIndex(t => t.Entity.Id == pin) < target)
                SavePick(user, slot, progressionId, granted);
        }
    }
}
