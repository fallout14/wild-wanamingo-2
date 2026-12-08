#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Shared._Misfits.Weapons.Ranged;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Input;
using Content.Shared.Interaction;
using Content.Shared.Weapons.Ranged;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Client.Input;
using Robust.Shared.GameObjects;
using Robust.Shared.Input;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// 2026-12-01 gun handling: a cycle key on Space; shotguns fire shells in the order they were loaded; machine guns
/// don't lock their bolt back when empty; single-action revolvers load one round per use from a speed loader or box;
/// the trench shotgun slam-fires (faster) while the cycle key is held.
/// </summary>
public sealed class GunHandlingTest : GameTest
{
    private static readonly EntProtoId Shotgun = "F14WeaponShotgun";
    private static readonly EntProtoId Trench = "F14WeaponShotgunTrench";
    private static readonly EntProtoId Buckshot = "F14ShellShotgun12";
    private static readonly EntProtoId Slug = "F14ShellShotgun12Slug";
    private static readonly EntProtoId Lmg = "F14WeaponLMG";
    private static readonly EntProtoId Smg = "F14WeaponSMG10mm";
    private static readonly EntProtoId SingleAction = "F14WeaponRevolver357SingleAction";
    private static readonly EntProtoId SpeedLoader = "F14SpeedLoader357";
    private static readonly EntProtoId Box357 = "F14MagazineBox357JFP";

    [Test]
    public async Task CycleKeyIsBoundToSpace()
    {
        await Pair.Client.WaitAssertion(() =>
        {
            var input = Pair.Client.ResolveDependency<IInputManager>();
            Assert.That(input.TryGetKeyBinding(ContentKeyFunctions.CycleFirearmAction, out var bind), "no cycle key binding");
            Assert.That(bind!.BaseKey, Is.EqualTo(Keyboard.Key.Space));
        });
    }

    // 2026-12-06: variable scopes step their zoom on numpad +
    [Test]
    public async Task ScopeZoomKeyIsBoundToNumpadAdd()
    {
        await Pair.Client.WaitAssertion(() =>
        {
            var input = Pair.Client.ResolveDependency<IInputManager>();
            Assert.That(input.TryGetKeyBinding(ContentKeyFunctions.CycleScopeMagnification, out var bind), "no scope zoom key binding");
            Assert.That(bind!.BaseKey, Is.EqualTo(Keyboard.Key.NumpadAdd));
        });
    }

    [Test]
    public async Task ShotgunFiresFirstLoadedShellFirst()
    {
        var entMan = Pair.Server.EntMan;
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            var guns = entMan.System<SharedGunSystem>();
            var gun = entMan.SpawnEntity(Shotgun, map.GridCoords);
            var tube = entMan.GetComponent<BallisticAmmoProviderComponent>(gun);
            guns.SetBallisticUnspawned((gun, tube), 0);

            var first = entMan.SpawnEntity(Slug, map.GridCoords);
            var second = entMan.SpawnEntity(Buckshot, map.GridCoords);
            Assert.That(guns.TryBallisticInsert((gun, tube), first, null));
            Assert.That(guns.TryBallisticInsert((gun, tube), second, null));

            Assert.That(Take(gun), Is.EqualTo(first), "the shell loaded first should fire first");
            Assert.That(Take(gun), Is.EqualTo(second));
        });

        EntityUid? Take(EntityUid gun)
        {
            var ammo = new List<(EntityUid? Entity, IShootable Shootable)>();
            entMan.EventBus.RaiseLocalEvent(gun, new TakeAmmoEvent(1, ammo, map.GridCoords, null));
            return ammo.Count == 1 ? ammo[0].Entity : null;
        }
    }

    [Test]
    public async Task MachineGunBoltStaysClosedWhenEmpty()
    {
        var entMan = Pair.Server.EntMan;
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            Assert.That(Empty(Lmg), Is.True, "a machine gun's bolt shouldn't lock back on an empty magazine");
            Assert.That(Empty(Smg), Is.False, "other magazine guns still lock back");
        });

        bool? Empty(EntProtoId id)
        {
            var guns = entMan.System<SharedGunSystem>();
            var gun = entMan.SpawnEntity(id, map.GridCoords);
            var chamber = entMan.GetComponent<ChamberMagazineAmmoProviderComponent>(gun);
            guns.SetBoltClosed(gun, chamber, true); // chamber a round
            Assert.That(guns.GetAmmoCount(gun), Is.GreaterThan(0), $"{id} spawned without ammo");
            for (var i = 0; i < 500 && guns.GetAmmoCount(gun) > 0; i++)
            {
                var ammo = new List<(EntityUid? Entity, IShootable Shootable)>();
                entMan.EventBus.RaiseLocalEvent(gun, new TakeAmmoEvent(1, ammo, map.GridCoords, null));
            }

            return chamber.BoltClosed;
        }
    }

    [TestCase("F14SpeedLoader357")]
    [TestCase("F14MagazineBox357JFP")]
    public async Task SingleActionLoadsOneRoundAtATime(string sourceId)
    {
        var entMan = Pair.Server.EntMan;
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            var guns = entMan.System<SharedGunSystem>();
            var user = entMan.SpawnEntity("MobHuman", map.GridCoords);
            var revolver = entMan.SpawnEntity(SingleAction, map.GridCoords);
            var source = entMan.SpawnEntity(sourceId, map.GridCoords);
            var cylinder = entMan.GetComponent<RevolverAmmoProviderComponent>(revolver);
            for (var i = 0; i < cylinder.Capacity; i++)
                guns.EmptyRevolver((revolver, cylinder));
            Assert.That(guns.GetAmmoCount(revolver), Is.Zero);
            var before = guns.GetAmmoCount(source);
            Assert.That(before, Is.GreaterThan(1), $"{sourceId} spawned nearly empty");

            for (var expected = 1; expected <= 2; expected++)
            {
                var ev = new InteractUsingEvent(user, source, revolver, map.GridCoords);
                entMan.EventBus.RaiseLocalEvent(revolver, ev);
                Assert.That(ev.Handled);
                Assert.That(guns.GetAmmoCount(revolver), Is.EqualTo(expected), "one round per use");
                Assert.That(guns.GetAmmoCount(source), Is.EqualTo(before - expected));
            }
        });
    }

    [TestCase("F14WeaponRevolver357SingleAction")]
    [TestCase("F14WeaponRevolver44SingleAction")]
    [TestCase("F14WeaponRevolver45SingleAction")]
    public async Task SingleActionsFanTheHammer(string id)
    {
        var entMan = Pair.Server.EntMan;
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            var gun = entMan.GetComponent<GunComponent>(entMan.SpawnEntity(id, map.GridCoords));
            Assert.That(gun.SelectedMode, Is.EqualTo(SelectiveFire.FullAuto), "hold the trigger to fan it");
            Assert.That(gun.FireRateModified, Is.GreaterThanOrEqualTo(3.5f));
        });
    }

    [Test]
    public async Task SingleActionUnloadsAndSwapsCasesOneAtATime()
    {
        var entMan = Pair.Server.EntMan;
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            var guns = entMan.System<SharedGunSystem>();
            var user = entMan.SpawnEntity("MobHuman", map.GridCoords);
            var revolver = entMan.SpawnEntity(SingleAction, map.GridCoords);
            var cylinder = entMan.GetComponent<RevolverAmmoProviderComponent>(revolver);
            var full = guns.GetAmmoCount(revolver);
            Assert.That(full, Is.EqualTo(cylinder.Capacity), "spawns loaded");

            // Unloading takes one round per use.
            guns.EmptyRevolver((revolver, cylinder), user);
            Assert.That(guns.GetAmmoCount(revolver), Is.EqualTo(full - 1), "the gate lets one round out at a time");

            // Fire every live round: the cylinder is left full of spent cases.
            var ammo = new List<(EntityUid? Entity, IShootable Shootable)>();
            entMan.EventBus.RaiseLocalEvent(revolver, new TakeAmmoEvent(cylinder.Capacity, ammo, map.GridCoords, user));
            Assert.That(cylinder.Chambers, Has.None.EqualTo(true), "all fired");
            var spent = cylinder.Chambers.Count(c => c == false);
            Assert.That(spent, Is.EqualTo(full - 1));

            // Each round loaded knocks out one spent case and takes its place.
            var box = entMan.SpawnEntity(Box357, map.GridCoords);
            for (var loaded = 1; loaded <= 2; loaded++)
            {
                entMan.EventBus.RaiseLocalEvent(revolver, new InteractUsingEvent(user, box, revolver, map.GridCoords));
                Assert.That(cylinder.Chambers.Count(c => c == true), Is.EqualTo(loaded), "one live round per use");
            }

            // The empty chamber took the first round, so only the second replaced a spent case.
            Assert.That(cylinder.Chambers.Count(c => c == false), Is.EqualTo(spent - 1), "a spent case came out");
        });
    }

    [Test]
    public async Task TrenchShotgunSlamFires()
    {
        var server = Pair.Server;
        var entMan = server.EntMan;
        var map = await Pair.CreateTestMap();
        var timing = server.ResolveDependency<IGameTiming>();
        EntityUid user = default, gun = default;
        var target = new EntityCoordinates(map.Grid, 5, 0);

        await server.WaitPost(() =>
        {
            user = entMan.SpawnEntity("MobHuman", map.GridCoords);
            gun = entMan.SpawnEntity(Trench, map.GridCoords);
            Assert.That(entMan.System<SharedHandsSystem>().TryPickupAnyHand(user, gun));
        });
        await server.WaitRunTicks(2 * timing.TickRate); // pickup cooldown

        var manual = entMan.System<ManualActionSystem>();
        var guns = entMan.System<SharedGunSystem>();
        var normalRate = 0f;
        await server.WaitAssertion(() =>
        {
            normalRate = entMan.GetComponent<GunComponent>(gun).FireRateModified;
            Assert.That(Shoot(), "first shot");
            Assert.That(entMan.GetComponent<ManualActionComponent>(gun).NeedsCycle, "a pump gun needs cycling after a shot");
        });
        await server.WaitRunTicks(timing.TickRate);
        await server.WaitAssertion(() => Assert.That(Shoot(), Is.False, "no second shot without cycling"));

        await server.WaitAssertion(() =>
        {
            manual.SetCycleHeld(user, true);
            Assert.That(manual.IsSlamFiring(user, gun), "holding the cycle key with the trench shotgun in hand");
            Assert.That(entMan.GetComponent<GunComponent>(gun).FireRateModified, Is.GreaterThan(normalRate),
                "slam-firing should be faster");
        });
        for (var i = 0; i < 3; i++)
        {
            // After the first, a third of a second apart: too quick for the normal 2 shots/s, fine at slam-fire's 4.
            await server.WaitRunTicks(i == 0 ? timing.TickRate : timing.TickRate / 3);
            await server.WaitAssertion(() => Assert.That(Shoot(), $"slam-fire shot {i + 1} with the cycle key held"));
        }

        await server.WaitAssertion(() =>
        {
            manual.SetCycleHeld(user, false);
            Assert.That(entMan.GetComponent<GunComponent>(gun).FireRateModified, Is.EqualTo(normalRate).Within(0.01f));
        });

        bool Shoot() => guns.AttemptShoot(user, (gun, entMan.GetComponent<GunComponent>(gun)), target);
    }
}
