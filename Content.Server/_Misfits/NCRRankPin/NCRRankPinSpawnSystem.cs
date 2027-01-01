// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14): Content.Server/_Misfits/NCRRankPin/NCRRankPinSpawnSystem.cs

using Content.Shared.GameTicking;
using Content.Server.GameTicking;
using Content.Server.Players.PlayTimeTracking;
using Content.Shared._Misfits.NCRRankPin;
using Content.Shared.Hands.EntitySystems;
using Content.Server._WW.Roles; // WW Change - faction ranks
using Content.Server.Chat.Managers; // WW Change - faction ranks
using Content.Shared.Inventory; // WW Change - faction ranks
using Content.Shared.Roles;
using Content.Server.Preferences.Managers; // WW Change - rank picker
using Content.Shared._Misfits.RankTitle; // WW Change - rank picker
using Robust.Shared.Player; // WW Change - rank picker
using Content.Server._Misfits.Clothing.Pins; // WW Change - pins on the uniform
using Content.Shared._Misfits.Clothing.Pins; // WW Change - pins on the uniform
using Content.Shared.Clothing.Components; // WW Change - pins on the uniform
using Robust.Shared.Prototypes;

namespace Content.Server._Misfits.NCRRankPin;

public sealed partial class NCRRankPinSpawnSystem : EntitySystem
{
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private PlayTimeTrackingManager _playTime = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private FactionRankSystem _factionRank = default!; // WW Change - faction ranks
    [Dependency] private InventorySystem _inventory = default!; // WW Change - faction ranks
    [Dependency] private IChatManager _chat = default!; // WW Change - faction ranks
    [Dependency] private ClothingPinSystem _pins = default!; // WW Change - pins on the uniform
    [Dependency] private IServerPreferencesManager _preferences = default!; // WW Change - rank picker

    public override void Initialize() =>
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawnComplete, after: new[] { typeof(FactionRankSystem) }); // WW Change - a picked rank replaces the job rank on the ID

    private void OnPlayerSpawnComplete(PlayerSpawnCompleteEvent args)
    {
        if (args.JobId == null)
            return;

        NCRRankPinProgressionPrototype? progression = null;
        foreach (var proto in _proto.EnumeratePrototypes<NCRRankPinProgressionPrototype>())
        {
            foreach (var protoJob in proto.Jobs)
            {
                if (protoJob.Id != args.JobId)
                    continue;
                progression = proto;
                break;
            }
            if (progression != null)
                break;
        }

        if (progression == null)
            return;

        // WW Change start - faction ranks: leadership's grant or cap, the player's own pick and one-at-a-time pins
        // adjust what playtime earned
        var earned = GetEarned(args.Player, progression);
        int? slot = _preferences.TryGetCachedPreferences(args.Player.UserId, out var prefs)
            ? prefs.SelectedCharacterIndex
            : null;
        var index = _factionRank.PickThreshold(progression, args.Player.UserId, earned, slot, out var full);
        if (full is { } fullPin && _proto.TryIndex(fullPin, out var fullProto))
        {
            _chat.DispatchServerMessage(args.Player,
                Loc.GetString("faction-rank-pin-full", ("rank", fullProto.Name)));
        }
        else
        {
            // Nobody moves up past their own pick by themselves, so tell them when a higher rank is open.
            var highest = _factionRank.GetHighest(progression, args.Player.UserId, earned);
            if (index < highest
                && _proto.TryIndex(progression.Thresholds[highest].Entity, out var higher)
                && higher.TryGetComponent<RankTitleComponent>(out var title, EntityManager.ComponentFactory))
            {
                _chat.DispatchServerMessage(args.Player,
                    Loc.GetString("faction-rank-available", ("rank", title.RankTitle)));
            }
        }

        if (index < 0)
            return;

        if (progression.StampOnId)
        {
            if (_proto.TryIndex(progression.Thresholds[index].Entity, out var rankProto)
                && rankProto.TryGetComponent<RankTitleComponent>(out var rank, EntityManager.ComponentFactory))
            {
                _factionRank.StampRank(args.Mob, rank.RankTitle, rank.Prefix ?? string.Empty);
            }

            return;
        }

        var pin = Spawn(progression.Thresholds[index].Entity, Transform(args.Mob).Coordinates);
        if (!PlaceRankPin(args.Mob, pin)) // WW Change - the uniform first, so the neck stays free for cloaks
            QueueDel(pin);
        // WW Change end
    }

    // WW Change - rank picker
    /// <summary>
    /// Index of the highest threshold a player's playtime reaches, or -1 for none.
    /// </summary>
    public int GetEarned(ICommonSession player, NCRRankPinProgressionPrototype progression)
    {
        if (!_playTime.TryGetTrackerTimes(player, out var times))
            return -1;

        return progression.GetEarned(times, _proto);
    }

    // WW Change - pins on the uniform
    /// <summary>
    /// Puts a rank pin on: the uniform, else the armour, else the neck, else a hand. False if none had room.
    /// </summary>
    public bool PlaceRankPin(EntityUid mob, EntityUid pin)
    {
        return TryPinToClothing(mob, pin)
            || _inventory.TryEquip(mob, pin, "neck", silent: true)
            || _hands.TryPickupAnyHand(mob, pin, checkActionBlocker: false);
    }

    /// <summary>
    /// Pins the rank pin to the mob's uniform, or its armour when the uniform won't take it.
    /// </summary>
    private bool TryPinToClothing(EntityUid mob, EntityUid pin)
    {
        if (!TryComp<ClothingPinComponent>(pin, out var pinComp))
            return false;

        foreach (var slot in new[] { "jumpsuit", "outerClothing" })
        {
            if (_inventory.TryGetSlotEntity(mob, slot, out var worn)
                && TryComp<ClothingComponent>(worn, out var clothing)
                && _pins.TryAttachPin(pin, pinComp, (worn.Value, clothing), mob, quiet: true))
            {
                return true;
            }
        }

        return false;
    }

    // WW Change: GetTrackerSeconds moved to NCRRankPinProgressionPrototype so the loadout sheet can use it.
}
