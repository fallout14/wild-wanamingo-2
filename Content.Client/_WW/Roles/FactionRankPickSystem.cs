// WW: rank picker, rebuilt from fallout14-template (https://github.com/fallout14/fallout14-template):
// Content.Client/_Misfits/FactionRank/FactionRankPreferenceSystem.cs.
using System.Linq;
using Content.Shared._Misfits.NCRRankPin;
using Content.Shared._WW.Roles;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._WW.Roles;

/// <summary>
/// Asks the server which rank pins each of the player's characters has unlocked, and sends their pick back.
/// </summary>
public sealed partial class FactionRankPickSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    /// <summary>
    /// Playtime keeps counting, so an answer is asked for again once it is this old.
    /// </summary>
    private static readonly TimeSpan CacheTime = TimeSpan.FromMinutes(1);

    private readonly Dictionary<int, FactionRankOptionsEvent> _options = new();
    private readonly Dictionary<int, TimeSpan> _requested = new();

    /// <summary>
    /// Raised with the character slot when the server's answer for it arrives.
    /// </summary>
    public event Action<int>? OptionsUpdated;

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<FactionRankOptionsEvent>(OnOptions);
    }

    private void OnOptions(FactionRankOptionsEvent ev)
    {
        _options[ev.Slot] = ev;
        OptionsUpdated?.Invoke(ev.Slot);
    }

    /// <summary>
    /// The pin progression a job climbs, or null for a job without rank pins.
    /// </summary>
    public NCRRankPinProgressionPrototype? GetProgression(ProtoId<JobPrototype> job)
    {
        return _proto.EnumeratePrototypes<NCRRankPinProgressionPrototype>().FirstOrDefault(p => p.Jobs.Contains(job));
    }

    /// <summary>
    /// Where a character stands on a progression, or null until the server has answered.
    /// </summary>
    public FactionRankStanding? GetStanding(int slot, NCRRankPinProgressionPrototype progression)
    {
        if (!_requested.TryGetValue(slot, out var asked) || _timing.RealTime - asked > CacheTime)
        {
            _requested[slot] = _timing.RealTime;
            RaiseNetworkEvent(new RequestFactionRankOptionsEvent(slot));
        }

        return _options.GetValueOrDefault(slot)?.Standings.FirstOrDefault(s => s.Progression == progression.ID);
    }

    /// <summary>
    /// Asks the server to wear this pin on this character. Its answer updates the dropdowns.
    /// </summary>
    public void SetPick(int slot, NCRRankPinProgressionPrototype progression, EntProtoId pin)
    {
        RaiseNetworkEvent(new SetFactionRankPickEvent(slot, progression.ID, pin));
    }
}
