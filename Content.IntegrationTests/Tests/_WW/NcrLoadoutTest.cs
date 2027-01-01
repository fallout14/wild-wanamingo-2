#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Inventory;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Content.Shared.Station.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// Every NCR, Military Police and Ranger job spawns a human with its starting gear, and the 2026-12-06 loadout
/// rework puts armour, belts and gloves on the body rather than in the issue kits.
/// </summary>
public sealed class NcrLoadoutTest : GameTest
{
    private static readonly ProtoId<JobPrototype> WeaponSpecialist = "F14NCRWeaponSpecialist";
    private static readonly ProtoId<JobPrototype> HeavyTrooper = "F14NCRHeavyTrooper";
    private static readonly ProtoId<JobPrototype> Medic = "F14NCRMedic";
    private static readonly ProtoId<JobPrototype> Trooper = "F14NCRTrooper";
    private static readonly ProtoId<JobPrototype> Doctor = "F14NCRDoctor";
    private static readonly ProtoId<JobPrototype> PlatoonLeader = "F14NCRPlatoonLeader";
    private const string NcrCowl = "F14ClothingMaskMS13Ncr";

    [Test]
    public async Task EveryNcrJobSpawnsWithItsGear()
    {
        var server = Pair.Server;
        var entMan = server.EntMan;
        var map = await Pair.CreateTestMap();
        var jobs = server.ProtoMan.EnumeratePrototypes<JobPrototype>()
            .Where(j => j.ID.StartsWith("F14NCR"))
            .Select(j => new ProtoId<JobPrototype>(j.ID))
            .ToList();

        Assert.That(jobs, Is.Not.Empty);
        foreach (var job in jobs)
        {
            EntityUid mob = default;
            await server.WaitPost(() =>
            {
                var profile = HumanoidCharacterProfile.RandomWithSpecies("Human");
                mob = entMan.System<StationSpawningSystem>().SpawnPlayerMob(map.GridCoords, job, profile, null);
            });
            await server.WaitRunTicks(1);
            await server.WaitAssertion(() => Assert.That(entMan.EntityExists(mob), $"{job} didn't spawn"));
        }
    }

    [Test]
    public async Task ReworkedRolesWearTheirGear()
    {
        var server = Pair.Server;
        var entMan = server.EntMan;
        var map = await Pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var inventory = entMan.System<InventorySystem>();
            var spawning = entMan.System<StationSpawningSystem>();

            string? Worn(EntityUid mob, string slot)
            {
                return inventory.TryGetSlotEntity(mob, slot, out var item)
                    ? entMan.GetComponent<MetaDataComponent>(item.Value).EntityPrototype?.ID
                    : null;
            }

            var profile = HumanoidCharacterProfile.RandomWithSpecies("Human");

            var specialist = spawning.SpawnPlayerMob(map.GridCoords, WeaponSpecialist, profile, null);
            Assert.That(Worn(specialist, "outerClothing"), Is.EqualTo("F14NCRPouchedCombatArmor"));
            Assert.That(Worn(specialist, "head"), Is.EqualTo("F14ClothingHeadHatNCRHelmetMetalDesert"));
            Assert.That(Worn(specialist, "belt"), Is.EqualTo("F14ClothingBeltNCR"));
            Assert.That(Worn(specialist, "gloves"), Is.EqualTo("F14ClothingHandsGlovesLeatherCombat"));

            // The suit's helmet and gauntlets only deploy onto a bare head and hands.
            var heavy = spawning.SpawnPlayerMob(map.GridCoords, HeavyTrooper, profile, null);
            Assert.That(Worn(heavy, "outerClothing"), Is.EqualTo("F14ClothingOuterPowerArmorT45NCRSalvaged"));
            Assert.That(Worn(heavy, "head"), Is.Null);
            Assert.That(Worn(heavy, "gloves"), Is.Null);

            var doctor = spawning.SpawnPlayerMob(map.GridCoords, Doctor, profile, null);
            Assert.That(Worn(doctor, "mask"), Is.EqualTo("ClothingMaskSterile"));
            Assert.That(Worn(doctor, "gloves"), Is.EqualTo("F14ClothingHandsMS13Nitrile"));
            Assert.That(Worn(doctor, "outerClothing"), Is.EqualTo("F14NCROfficerArmor"));

            var platoonLeader = spawning.SpawnPlayerMob(map.GridCoords, PlatoonLeader, profile, null);
            Assert.That(Worn(platoonLeader, "outerClothing"), Is.EqualTo("F14NCROfficerArmor"));

            var medic = spawning.SpawnPlayerMob(map.GridCoords, Medic, profile, null);
            Assert.That(Worn(medic, "gloves"), Is.EqualTo("F14ClothingHandsMS13Nitrile"));
            Assert.That(Worn(medic, "mask"), Is.EqualTo("ClothingMaskSterile"));
            Assert.That(Worn(medic, "head"), Is.EqualTo("F14ClothingHeadHatNCRHelmetMetalMedic"));

            var trooper = spawning.SpawnPlayerMob(map.GridCoords, Trooper, profile, null);
            Assert.That(Worn(trooper, "outerClothing"), Is.EqualTo("F14ClothingOuterNCRVestDesert"));
            Assert.That(Worn(trooper, "gloves"), Is.EqualTo("F14ClothingHandsGlovesNCR"));
            Assert.That(Worn(trooper, "pocket2"), Is.EqualTo("F14KnifeBayonet"));
            Assert.That(inventory.TryGetSlotEntity(trooper, "back", out var pack));
            Assert.That(entMan.GetComponent<TransformComponent>(pack!.Value).ChildCount, Is.GreaterThan(0));
            Assert.That(entMan.AllEntities<MetaDataComponent>().Any(e => e.Comp.EntityPrototype?.ID == NcrCowl),
                "no NCR cowl was spawned");
        });
    }
}
