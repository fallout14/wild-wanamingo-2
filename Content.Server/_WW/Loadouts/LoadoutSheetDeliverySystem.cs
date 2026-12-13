// Rebuilt from fallout14-template's LoadoutKitSystem (https://github.com/fallout14/fallout14-template):
// Content.Server/_Misfits/LoadoutKit/LoadoutKitSystem.cs (weapon and ammo placement). Clothing picks are plain
// Wizden loadout equipment; this only places what isn't worn.
using Content.Shared._WW.Loadouts;
using Content.Shared.Clothing;
using Content.Shared.GameTicking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Robust.Shared.Prototypes;

namespace Content.Server._WW.Loadouts;

/// <summary>
/// Places the loadout sheet's weapons, ammo and supplies once a player has spawned with their job's gear: a primary
/// on suit storage or the back, a sidearm on the belt, ammo and supplies in the belt and then the bag. Anything without
/// room goes in a hand, and as a last resort at their feet.
/// </summary>
public sealed partial class LoadoutSheetDeliverySystem : EntitySystem
{
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedStorageSystem _storage = default!;

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawnComplete);
    }

    private void OnPlayerSpawnComplete(PlayerSpawnCompleteEvent args)
    {
        if (args.JobId == null)
            return;

        var role = LoadoutSystem.GetJobPrototype(args.JobId);
        if (!args.Profile.Loadouts.TryGetValue(role, out var loadout))
            return;

        Deliver(args.Mob, loadout);
    }

    /// <summary>
    /// Places every sheet item the role loadout picks on the mob.
    /// </summary>
    public void Deliver(EntityUid mob, RoleLoadout loadout)
    {
        foreach (var picks in loadout.SelectedLoadouts.Values)
        {
            foreach (var pick in picks)
            {
                if (!_proto.TryIndex(pick.Prototype, out var proto))
                    continue;

                foreach (var (key, items) in proto.Storage)
                {
                    foreach (var item in items)
                    {
                        Place(mob, key, Spawn(item, Transform(mob).Coordinates));
                    }
                }
            }
        }
    }

    private void Place(EntityUid mob, string key, EntityUid item)
    {
        var placed = key switch
        {
            LoadoutSheetStorage.Primary => TryEquip(mob, item, "suitstorage") || TryEquip(mob, item, "back")
                || TryHand(mob, item) || TryStore(mob, item, "back"),
            LoadoutSheetStorage.Sidearm => TryStore(mob, item, "belt") || TryPocket(mob, item)
                || TryStore(mob, item, "back") || TryHand(mob, item),
            LoadoutSheetStorage.Bag => TryStore(mob, item, "belt") || TryStore(mob, item, "back")
                || TryPocket(mob, item) || TryHand(mob, item),
            _ => true, // a real slot name: Wizden's loadout equip already handled it
        };

        if (!placed)
            Log.Warning($"No room on {ToPrettyString(mob)} for loadout item {ToPrettyString(item)}; left at their feet");
    }

    private bool TryEquip(EntityUid mob, EntityUid item, string slot)
    {
        return !_inventory.TryGetSlotEntity(mob, slot, out _)
            && _inventory.TryEquip(mob, item, slot, silent: true);
    }

    private bool TryPocket(EntityUid mob, EntityUid item)
    {
        return TryEquip(mob, item, "pocket1") || TryEquip(mob, item, "pocket2");
    }

    private bool TryStore(EntityUid mob, EntityUid item, string slot)
    {
        return _inventory.TryGetSlotEntity(mob, slot, out var container)
            && TryComp<StorageComponent>(container, out var storage)
            && _storage.Insert(container.Value, item, out _, storageComp: storage, playSound: false);
    }

    private bool TryHand(EntityUid mob, EntityUid item)
    {
        return _hands.TryPickupAnyHand(mob, item, checkActionBlocker: false);
    }
}
