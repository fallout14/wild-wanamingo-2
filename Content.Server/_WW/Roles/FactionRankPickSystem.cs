// WW: rank picker, rebuilt from fallout14-template's FactionRankSystem
// (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/FactionRank/FactionRankSystem.cs (Lobby).
using Content.Server._Misfits.NCRRankPin;
using Content.Server.Preferences.Managers;
using Content.Shared._Misfits.NCRRankPin;
using Content.Shared._WW.Roles;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._WW.Roles;

/// <summary>
/// Answers the lobby's rank dropdowns: tells a player which ranks a character has unlocked by playtime or promotion,
/// and saves the one they pick after checking it is unlocked.
/// </summary>
public sealed partial class FactionRankPickSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IServerPreferencesManager _preferences = default!;
    [Dependency] private FactionRankSystem _ranks = default!;
    [Dependency] private NCRRankPinSpawnSystem _pins = default!;

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<RequestFactionRankOptionsEvent>(OnRequestOptions);
        SubscribeNetworkEvent<SetFactionRankPickEvent>(OnSetPick);
    }

    private void OnRequestOptions(RequestFactionRankOptionsEvent ev, EntitySessionEventArgs args)
    {
        if (HasCharacter(args.SenderSession, ev.Slot))
            SendOptions(args.SenderSession, ev.Slot);
    }

    private void OnSetPick(SetFactionRankPickEvent ev, EntitySessionEventArgs args)
    {
        var session = args.SenderSession;
        if (!HasCharacter(session, ev.Slot)
            || !_proto.TryIndex<NCRRankPinProgressionPrototype>(ev.Progression, out var progression))
        {
            return;
        }

        var highest = _ranks.GetHighest(progression, session.UserId, _pins.GetEarned(session, progression));
        _ranks.TrySetPick(progression, session.UserId, ev.Slot, ev.Pin, highest);

        // Sent back even when refused, so the dropdown returns to the rank they really wear.
        SendOptions(session, ev.Slot);
    }

    private bool HasCharacter(ICommonSession session, int slot)
    {
        return _preferences.TryGetCachedPreferences(session.UserId, out var prefs) && prefs.Characters.ContainsKey(slot);
    }

    private void SendOptions(ICommonSession session, int slot)
    {
        var standings = new List<FactionRankStanding>();
        foreach (var progression in _proto.EnumeratePrototypes<NCRRankPinProgressionPrototype>())
        {
            var earned = _pins.GetEarned(session, progression);
            var highest = _ranks.GetHighest(progression, session.UserId, earned);
            var held = _ranks.GetHeld(progression, session.UserId, slot, highest);
            standings.Add(new FactionRankStanding(progression.ID, earned, highest, held));
        }

        RaiseNetworkEvent(new FactionRankOptionsEvent(slot, standings), session);
    }
}
