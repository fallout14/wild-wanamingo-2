// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Weapons/N14AmmoBackpackSystem.cs
// Changed for Wild Wanamingo: the bulk belt transfer uses Wizden's TakeAmmoEvent and TryBallisticInsert instead of
// Misfits' added gun-system helpers.
using Content.Shared.Containers.ItemSlots;
using Content.Shared.DoAfter;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Inventory;
using Content.Shared.Popups;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Systems;
using System.Linq;
using Content.Shared.Weapons.Ranged;
using Content.Shared.Weapons.Ranged.Events;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Weapons;

/// <summary>
/// Manages the belt-fed super-heavy weapon ammo backpacks.
///     A backpack with an <see cref="N14AmmoBackpackComponent"/> carries a heavy weapon in a
///     cradle slot and feeds it ammo directly. The pack is loaded by another player clicking
///     the WEARER with an ammo box or a loaded belt, and the wearer can never load their own
///     pack. Runs shared so client prediction blocks the interaction immediately.
/// </summary>
public sealed partial class N14AmmoBackpackSystem : EntitySystem
{
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedContainerSystem _containers = default!;
    [Dependency] private ItemSlotsSystem _itemSlots = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedGunSystem _gun = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedAudioSystem _audio = default!;

    // Dropped weapons waiting to snap back into their pack's gun cradle. Deferred until the next tick to avoid the dropped gun being re-inserted into the pack before the drop finishes processing.
    private readonly List<(EntityUid Gun, EntityUid Pack, EntityUid? User)> _snapBack = new();

    public override void Initialize()
    {
        base.Initialize();

        // Block the wearer from loading their own pack by interacting with the pack item directly.
        SubscribeLocalEvent<N14AmmoBackpackComponent, InteractUsingEvent>(OnPackItemInteract, before: [typeof(SharedGunSystem)]);

        // Allow others to load the worn pack by using ammo on the player wearing it.
        SubscribeLocalEvent<InteractUsingEvent>(OnInteractWearer, before: [typeof(SharedGunSystem)]);

        // Snap the backpack-fed weapon back into the pack's cradle when it is dropped or thrown.
        SubscribeLocalEvent<N14BackpackFedWeaponComponent, DroppedEvent>(OnBackpackFedWeaponDropped);

        // Linked belts dump their entire contents into the pack in a single action.
        SubscribeLocalEvent<N14LinkedBeltComponent, N14BulkAmmoFillDoAfterEvent>(OnBulkAmmoFillDoAfter);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (!_net.IsServer || _snapBack.Count == 0)
            return;

        for (var i = _snapBack.Count - 1; i >= 0; i--)
        {
            var (gun, pack, user) = _snapBack[i];
            _snapBack.RemoveAt(i);

            if (Deleted(gun) || Deleted(pack) || !TryComp<N14AmmoBackpackComponent>(pack, out var packComp))
                continue;

            // No longer lying on the floor (re-picked up or stowed somewhere): leave it be.
            if (_containers.IsEntityInContainer(gun))
                continue;

            if (!_itemSlots.TryGetSlot(pack, packComp.CradleSlot, out var slot) || slot.HasItem)
                continue;

            _itemSlots.TryInsert(pack, packComp.CradleSlot, gun, user);
        }
    }

    private void OnPackItemInteract(EntityUid uid, N14AmmoBackpackComponent comp, InteractUsingEvent args)
    {
        // Only interactions that could feed ammo into the pack (ammo boxes, belts) are gated.
        if (!HasComp<BallisticAmmoProviderComponent>(args.Used))
            return;

        // The wearer can never load their own pack. Anyone else may load it while it is worn.
        if (!IsWornOnBack(uid, args.User))
            return;

        _popup.PopupClient(Loc.GetString(comp.CannotSelfLoadPopup), uid, args.User);
        args.Handled = true;
    }

    private void OnInteractWearer(InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        // Used must be a ballistic ammo giver (ammo box or loaded belt).
        if (!TryComp<BallisticAmmoProviderComponent>(args.Used, out var giverComp))
            return;

        // The target must be a person wearing an ammo backpack on their back.
        if (!TryGetWornPack(args.Target, out var pack) ||
            !TryComp<BallisticAmmoProviderComponent>(pack, out var recieverComp))
            return;

        // The wearer can never load their own pack. TryGetWornPack guarantees the marker is present, so the pack's own popup loc can be used.
        if (args.Target == args.User)
        {
            var packComp = Comp<N14AmmoBackpackComponent>(pack);
            _popup.PopupClient(Loc.GetString(packComp.CannotSelfLoadPopup), pack, args.User);
            args.Handled = true;
            return;
        }

        // Mirror the vanilla ballistic transfer guards so mismatched ammo gets a proper popup instead of being shoved into the feed belt.
        if (GetShots(recieverComp) == recieverComp.Capacity)
        {
            _popup.PopupPredicted(
                Loc.GetString("gun-ballistic-transfer-target-full", ("entity", MetaData(pack).EntityName)),
                pack, args.User);
            args.Handled = true;
            return;
        }

        if (GetShots(giverComp) == 0)
        {
            _popup.PopupPredicted(
                Loc.GetString("gun-ballistic-transfer-empty", ("entity", MetaData(args.Used).EntityName)),
                args.Used, args.User);
            args.Handled = true;
            return;
        }

        if (recieverComp.Whitelist?.Tags is null || giverComp.Whitelist?.Tags is null ||
            !recieverComp.Whitelist.Tags.Any(giverComp.Whitelist.Tags.Contains))
        {
            _popup.PopupPredicted(
                Loc.GetString("gun-ballistic-transfer-invalid",
                    ("ammoEntity", MetaData(args.Used).EntityName),
                    ("targetEntity", MetaData(pack).EntityName)),
                args.Used, args.User);
            args.Handled = true;
            return;
        }

        // Linked belts are shoved into the pack's feed in a single action.
        if (HasComp<N14LinkedBeltComponent>(args.Used))
        {
            args.Handled = _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User,
                    giverComp.FillDelay, new N14BulkAmmoFillDoAfterEvent(), used: args.Used, target: pack, eventTarget: args.Used)
            {
                BreakOnMove = false,
                BreakOnDamage = false,
                NeedHand = true,
                BlockDuplicate = true,
                RequireCanInteract = true,
                BreakOnDropItem = true,
            });
            return;
        }

        // Ammo boxes keep the standard ballistic repeat-fill.
        args.Handled = _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User,
                giverComp.FillDelay, new AmmoFillDoAfterEvent(), used: args.Used, target: pack, eventTarget: args.Used)
        {
            BreakOnMove = false,
            BreakOnDamage = false,
            NeedHand = true,
            BlockDuplicate = true,
            RequireCanInteract = true,
            BreakOnDropItem = true,
        });
    }

    private void OnBulkAmmoFillDoAfter(EntityUid uid, N14LinkedBeltComponent comp, N14BulkAmmoFillDoAfterEvent args)
    {
        if (args.Cancelled)
            return;

        if (!TryComp<BallisticAmmoProviderComponent>(uid, out var giverComp) ||
            args.Target is not { } target ||
            !TryComp<BallisticAmmoProviderComponent>(target, out var recieverComp))
            return;

        // Transfer as much of the belt as the pack can take, all at once.
        var toTake = Math.Min(GetShots(giverComp), recieverComp.Capacity - GetShots(recieverComp));
        if (toTake <= 0)
            return;

        var ammo = new List<(EntityUid? Entity, IShootable Shootable)>();
        RaiseLocalEvent(uid, new TakeAmmoEvent(toTake, ammo, Transform(uid).Coordinates, args.User));

        var inserted = false;
        foreach (var (round, _) in ammo)
        {
            if (round is not { } roundUid)
                continue;

            // Suppress the per-round click; one insert sound plays for the whole belt below.
            inserted |= _gun.TryBallisticInsert((target, recieverComp), roundUid, args.User, suppressInsertionSound: true);

            // Rounds the client spawned for prediction are thrown away; the server's copies are the real ones.
            if (IsClientSide(roundUid))
                Del(roundUid);
        }

        if (inserted)
            _audio.PlayPredicted(recieverComp.SoundInsert, target, args.User);
    }

    /// <summary>
    /// Rounds left in a ballistic provider, counting ones not yet spawned.
    /// </summary>
    private static int GetShots(BallisticAmmoProviderComponent provider)
    {
        return provider.Entities.Count + provider.UnspawnedCount;
    }

    private void OnBackpackFedWeaponDropped(EntityUid uid, N14BackpackFedWeaponComponent comp, DroppedEvent args)
    {
        // Snap back into the cradle of a pack worn by whoever dropped the weapon.
        if (!TryGetWornPack(args.User, out var pack) ||
            !TryComp<N14AmmoBackpackComponent>(pack, out var packComp))
            return;

        // Cradle already occupied: the drop stands.
        if (!_itemSlots.TryGetSlot(pack, packComp.CradleSlot, out var slot) || slot.HasItem)
            return;

        // Deferred to the next tick.
        _snapBack.Add((uid, pack, args.User));
    }

    private bool TryGetWornPack(EntityUid target, out EntityUid pack)
    {
        pack = EntityUid.Invalid;

        if (!_inventory.TryGetContainerSlotEnumerator(target, out var enumerator, SlotFlags.BACK))
            return false;

        while (enumerator.NextItem(out var item))
        {
            if (!HasComp<N14AmmoBackpackComponent>(item))
                continue;

            pack = item;
            return true;
        }

        return false;
    }

    private bool IsWornOnBack(EntityUid backpack, EntityUid user)
    {
        if (!_containers.TryGetContainingContainer((backpack, null, null), out var container))
            return false;

        return container.Owner == user && (container.ID == "back" || container.ID == "back2");
    }
}
