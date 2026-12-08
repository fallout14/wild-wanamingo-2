#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Shared._WW.Traps;
using Content.Shared._WW.Weapons.Cover;
using Content.Shared.Body.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.StepTrigger.Systems;
using Content.Shared.Trigger.Components.Triggers;
using Content.Shared.Trigger.Systems;
using Content.Shared.Weapons.Hitscan.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// Sandbags and metal barricades are cover: they stop bullets and lasers fired from a distance, but someone right
/// behind them can fire out. Barbed wire rattles, makes you bleed and scream (once per cooldown, not every tile).
/// </summary>
[TestOf(typeof(F14CoverSystem))]
public sealed class CoverAndBarbedWireTest : GameTest
{
    private static readonly EntProtoId Sandbags = "F14BarricadeSandbagSingle";
    private static readonly EntProtoId MetalBarricade = "F14BarricadeMetal";

    [Test]
    public async Task CoverPrototypes()
    {
        var entMan = Pair.Server.EntMan;
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            // 2026-12-05: concrete barricades and barriers are cover too
            foreach (var id in new EntProtoId[] { Sandbags, MetalBarricade, "F14BarricadeConcreteBarrier",
                         "F14DecorConcreteBarrier", "F14DecorConcreteBarrierDamaged", "F14DecorConcreteBarrierStriped",
                         // 2026-12-06: tank traps and car wrecks stop shots too
                         "F14BarricadeTanktrap", "F14WreckCoupe", "F14WreckVan" })
            {
                var ent = entMan.SpawnEntity(id, map.GridCoords);
                Assert.That(entMan.HasComponent<F14CoverComponent>(ent), $"{id} should be cover");
                var catchesBullets = entMan.GetComponent<Robust.Shared.Physics.FixturesComponent>(ent).Fixtures.Values
                    .Any(f => (f.CollisionLayer & (int) Content.Shared.Physics.CollisionGroup.BulletImpassable) != 0);
                Assert.That(catchesBullets, $"{id} needs a BulletImpassable fixture to stop projectiles");
            }

            // 2026-12-07: vans are too tall to shoot over, even from right behind them
            var van = entMan.SpawnEntity("F14WreckVan", map.GridCoords);
            Assert.That(entMan.GetComponent<F14CoverComponent>(van).PassRange, Is.Zero);
        });
    }

    // A sandbag wall along row 0 (x 0..6), the shooter crouched behind its west end, firing at a shallow angle out over
    // it: the shot crosses bags two to four tiles along, none of them next to the shooter. 2026-12-02 playtest bug:
    // the second bag along caught the shot. A separate wall further out (x 8, rows 1..3) still stops it.
    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public async Task ShallowShotOverOwnWallPasses(bool laser, bool enemyWall)
    {
        var server = Pair.Server;
        var entMan = server.EntMan;
        var map = await Pair.CreateTestMap();
        var wall = new List<EntityUid>();
        EntityUid shooter = default, gun = default, target = default, bystander = default, enemyBag = default;
        var from = new EntityCoordinates(map.Grid, 0.5f, -0.5f);
        var aim = new System.Numerics.Vector2(11.5f, 3.5f) - new System.Numerics.Vector2(0.5f, -0.5f);
        var direction = System.Numerics.Vector2.Normalize(aim);

        await server.WaitPost(() =>
        {
            var mapSys = entMan.System<SharedMapSystem>();
            for (var x = -1; x <= 13; x++)
            for (var y = -2; y <= 5; y++)
                mapSys.SetTile(map.Grid, new Vector2i(x, y), map.Tile.Tile);

            for (var x = 0; x <= 6; x++)
                wall.Add(entMan.SpawnEntity(Sandbags, new EntityCoordinates(map.Grid, x + 0.5f, 0.5f)));
            if (enemyWall)
            {
                for (var y = 1; y <= 3; y++)
                {
                    var bag = entMan.SpawnEntity(Sandbags, new EntityCoordinates(map.Grid, 8.5f, y + 0.5f));
                    if (y == 2)
                        enemyBag = bag;
                }
            }

            shooter = entMan.SpawnEntity("MobHuman", from);
            if (laser)
                gun = entMan.SpawnEntity("F14WeaponLaserPistolWattz", from);
            target = entMan.SpawnEntity("MobHuman", new EntityCoordinates(map.Grid, 11.5f, 3.5f));
            bystander = entMan.SpawnEntity("MobHuman", new EntityCoordinates(map.Grid, 11.5f, -1.5f));
        });
        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            if (laser)
            {
                var beam = entMan.SpawnEntity("F14MFLaserRed", from);
                var trace = new HitscanTraceEvent { FromCoordinates = from, ShotDirection = direction, Gun = gun, Shooter = shooter };
                entMan.EventBus.RaiseLocalEvent(beam, ref trace);
            }
            else
            {
                var bullet = entMan.SpawnEntity("F14Bullet357", from);
                entMan.System<SharedGunSystem>().ShootProjectile(bullet, direction, System.Numerics.Vector2.Zero, null, shooter);
            }
        });
        await server.WaitRunTicks(30);

        await server.WaitAssertion(() =>
        {
            var damageable = entMan.System<DamageableSystem>();
            foreach (var bag in wall)
                Assert.That(damageable.GetTotalDamage((bag, null)).Float(), Is.Zero, "the shot should clear the shooter's own wall");

            var shotDamage = (damageable.GetTotalDamage((target, null)) - damageable.GetTotalDamage((bystander, null))).Float();
            if (enemyWall)
            {
                Assert.That(damageable.GetTotalDamage((enemyBag, null)).Float(), Is.GreaterThan(0f), "a separate wall further out still stops it");
                Assert.That(shotDamage, Is.Zero.Within(0.01f));
            }
            else
            {
                Assert.That(shotDamage, Is.GreaterThan(1f), "and hits whoever is out front");
            }
        });
    }

    // Shooter at x, sandbags at 3, target at 5 (all on row 0).
    [TestCase(false, 0, true)]
    [TestCase(false, 2, false)]
    [TestCase(true, 0, true)]
    [TestCase(true, 2, false)]
    public async Task CoverStopsShotsUnlessShooterIsBehindIt(bool laser, int shooterX, bool blocked)
    {
        var server = Pair.Server;
        var entMan = server.EntMan;
        var map = await Pair.CreateTestMap();
        EntityUid shooter = default, gun = default, cover = default, target = default, bystander = default;
        var from = new EntityCoordinates(map.Grid, shooterX + 0.5f, 0.5f);

        await server.WaitPost(() =>
        {
            var mapSys = entMan.System<SharedMapSystem>();
            for (var x = -1; x <= 7; x++)
            for (var y = -1; y <= 1; y++)
                mapSys.SetTile(map.Grid, new Vector2i(x, y), map.Tile.Tile);

            shooter = entMan.SpawnEntity("MobHuman", from);
            if (laser)
                gun = entMan.SpawnEntity("F14WeaponLaserPistolWattz", from);
            cover = entMan.SpawnEntity(Sandbags, new EntityCoordinates(map.Grid, 3.5f, 0.5f));
            target = entMan.SpawnEntity("MobHuman", new EntityCoordinates(map.Grid, 5.5f, 0.5f));
            // The test map has no air, so everyone takes a little pressure/cold damage; compare against someone
            // standing out of the line of fire.
            bystander = entMan.SpawnEntity("MobHuman", new EntityCoordinates(map.Grid, 5.5f, 1.5f));
        });
        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            var gunSys = entMan.System<SharedGunSystem>();
            if (laser)
            {
                // A laser beam fired dead straight (a real gun adds spread, which makes the hit a coin toss).
                var beam = entMan.SpawnEntity("F14MFLaserRed", from);
                var trace = new HitscanTraceEvent
                {
                    FromCoordinates = from,
                    ShotDirection = new System.Numerics.Vector2(1, 0),
                    Gun = gun,
                    Shooter = shooter,
                };
                entMan.EventBus.RaiseLocalEvent(beam, ref trace);
            }
            else
            {
                // A bullet straight out of the shooter, as a gun would fire it.
                var bullet = entMan.SpawnEntity("F14Bullet357", from);
                gunSys.ShootProjectile(bullet, new System.Numerics.Vector2(1, 0), System.Numerics.Vector2.Zero, null, shooter);
            }
        });
        await server.WaitRunTicks(30);

        await server.WaitAssertion(() =>
        {
            var damageable = entMan.System<DamageableSystem>();
            var coverDamage = damageable.GetTotalDamage((cover, null));
            var shotDamage = (damageable.GetTotalDamage((target, null)) - damageable.GetTotalDamage((bystander, null))).Float();
            if (blocked)
            {
                Assert.That(coverDamage.Float(), Is.GreaterThan(0f), "the sandbags should soak up the shot");
                Assert.That(shotDamage, Is.Zero.Within(0.01f), "the man behind the sandbags shouldn't be hit");
            }
            else
            {
                Assert.That(coverDamage.Float(), Is.Zero, "a shot from right behind the sandbags goes over them");
                Assert.That(shotDamage, Is.GreaterThan(1f), "and hits whoever is out front");
            }
        });
    }

    [TestCase("F14BarbedWireLoose")]
    [TestCase("F14BarbedWireFence")]
    [TestCase("F14BarricadeRazorwire")]
    public async Task BarbedWireCutsAndScreams(string wireId)
    {
        var server = Pair.Server;
        var entMan = server.EntMan;
        var map = await Pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var triggers = entMan.System<TriggerSystem>();
            var wire = entMan.SpawnEntity(wireId, map.GridCoords);
            var victim = entMan.SpawnEntity("MobHuman", map.GridCoords);
            if (wireId == "F14BarbedWireFence")
                Assert.That(entMan.GetComponent<TriggerOnCollideComponent>(wire).FixtureID, Is.EqualTo("fix1"));
            else
            {
                // 2026-12-07: a step trigger only fires if something on the wire agrees to it; loose wire had nothing
                var attempt = new StepTriggerAttemptEvent { Source = wire, Tripper = victim };
                entMan.EventBus.RaiseLocalEvent(wire, ref attempt);
                Assert.That(attempt.Continue && !attempt.Cancelled, "walking onto the wire should set it off");
            }

            triggers.Trigger(wire, victim);
            Assert.That(entMan.GetComponent<BloodstreamComponent>(victim).BleedAmount, Is.GreaterThan(0f), "the wire should make you bleed");
            Assert.That(entMan.TryGetComponent<F14TriggerEmoteCooldownComponent>(victim, out var cooldown), "the wire should make you scream");
            var next = cooldown!.NextEmote;

            triggers.Trigger(wire, victim);
            Assert.That(cooldown.NextEmote, Is.EqualTo(next), "no second scream inside the cooldown");
        });
    }
}
