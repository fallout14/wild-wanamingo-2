#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server._WW.Loadouts;
using Content.Shared._WW.Loadouts;
using Content.Shared.Clothing.Components;
using Content.Shared.Inventory;
using Content.Shared.Preferences;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Roles;
using Content.Shared.Station.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// The loadout sheet (Resources/Prototypes/_WW/Loadouts/loadout_sheet.yml), fallout14-template's character-sheet
/// loadouts rebuilt on Wizden role loadouts: defaults match the retired issue kits, rank and job locks hold, and a
/// player spawns wearing and carrying their picks with nothing left on the floor.
/// </summary>
[TestOf(typeof(LoadoutSheetDeliverySystem))]
public sealed class LoadoutSheetTest : GameTest
{
    private static readonly HashSet<string> SheetSlots = new()
    {
        "head", "eyes", "mask", "ears", "neck", "jumpsuit", "outerClothing", "gloves", "belt", "shoes", "back",
        LoadoutSheetStorageSlots.Primary, LoadoutSheetStorageSlots.Sidearm, LoadoutSheetStorageSlots.Melee,
        LoadoutSheetStorageSlots.Supplies,
    };

    [Test]
    public async Task SheetGroupsNameKnownSlots()
    {
        var protoMan = Pair.Server.ProtoMan;
        var groups = protoMan.EnumeratePrototypes<LoadoutGroupPrototype>().Where(g => g.SheetSlot != null).ToList();
        Assert.That(groups, Has.Count.GreaterThan(50), "the loadout sheet groups are missing");

        foreach (var group in groups)
            Assert.That(SheetSlots, Does.Contain(group.SheetSlot), $"{group.ID} names an unknown sheet slot");

        await Task.CompletedTask;
    }

    [Test]
    public async Task EveryClothingOptionFitsItsSlot()
    {
        var server = Pair.Server;
        var entMan = server.EntMan;
        var protoMan = server.ProtoMan;
        var map = await Pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var inventory = entMan.System<InventorySystem>();
            var mob = entMan.SpawnEntity("MobHuman", map.GridCoords);
            var problems = new List<string>();

            var options = protoMan.EnumeratePrototypes<LoadoutGroupPrototype>()
                .Where(g => g.SheetSlot is { } slot && char.IsLower(slot[0]))
                .SelectMany(g => g.Loadouts)
                .Distinct();

            foreach (var id in options)
            {
                foreach (var (slot, item) in protoMan.Index(id).Equipment)
                {
                    var uid = entMan.SpawnEntity(item, map.GridCoords);
                    if (!inventory.TryGetSlot(mob, slot, out var definition))
                        problems.Add($"{id}: humans have no {slot} slot");
                    else if (!entMan.TryGetComponent<ClothingComponent>(uid, out var clothing))
                        problems.Add($"{id}: {item} isn't clothing");
                    else if ((clothing.Slots & definition.SlotFlags) == SlotFlags.NONE)
                        problems.Add($"{id}: {item} can't be worn in {slot}");

                    entMan.DeleteEntity(uid);
                }
            }

            entMan.DeleteEntity(mob);
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        });
    }

    [Test]
    public async Task RankAndJobLocks()
    {
        var server = Pair.Server;
        await server.WaitAssertion(() =>
        {
            var collection = IoCManager.Instance!;
            var profile = HumanoidCharacterProfile.RandomWithSpecies("Human");

            bool Valid(string job, string loadout)
            {
                var roleLoadout = new RoleLoadout(LoadoutSystemJob(job));
                return roleLoadout.IsValid(profile, null, loadout, collection, out _);
            }

            // Marksman rifles came with platoon leader kits: a trooper can't take one yet, the commander can.
            Assert.That(Valid("F14NCRTrooper", "F14SheetNCRWeaponRifle556Marksman"), Is.False);
            Assert.That(Valid("F14NCRPlatoonLeader", "F14SheetNCRWeaponRifle556Marksman"), Is.True);
            Assert.That(Valid("F14NCRBaseCommander", "F14SheetNCRWeaponRifle556Marksman"), Is.True);

            // The trooper's service rifle is open to every NCR rank.
            Assert.That(Valid("F14NCRTrooper", "F14SheetNCRWeaponRifle556Service"), Is.True);
            Assert.That(Valid("F14NCRBaseCommander", "F14SheetNCRWeaponRifle556Service"), Is.True);

            // Specialist gear stays with the specialists, whatever the rank.
            foreach (var heavy in new[]
                     {
                         "F14SheetNCRWeaponMinigun", "F14SheetNCRSuperSledgeHammer",
                         "F14SheetNCRHeavyTrooperSalvagedPowerArmorT45",
                     })
            {
                Assert.That(Valid("F14NCRHeavyTrooper", heavy), Is.True, heavy);
                Assert.That(Valid("F14NCRWeaponSpecialist", heavy), Is.False, heavy);
                Assert.That(Valid("F14NCRBaseCommander", heavy), Is.False, heavy);
            }

            // The light machine gun is for the heavy trooper and the weapon specialist.
            Assert.That(Valid("F14NCRHeavyTrooper", "F14SheetNCRWeaponLMG"), Is.True);
            Assert.That(Valid("F14NCRWeaponSpecialist", "F14SheetNCRWeaponLMG"), Is.True);
            Assert.That(Valid("F14NCRBaseCommander", "F14SheetNCRWeaponLMG"), Is.False);

            Assert.That(Valid("F14NCRQuartermaster", "F14SheetNCRClothingHeadHatNCRBeretQM"), Is.True);
            Assert.That(Valid("F14NCRBaseCommander", "F14SheetNCRClothingHeadHatNCRBeretQM"), Is.False);
            Assert.That(Valid("F14NCRTrooper", "F14SheetNCRClothingNeckCloakNCR"), Is.True);

            // Supplies belong to their own job.
            Assert.That(Valid("F14NCRTrooper", "F14SheetSuppliesNCRTrooper"), Is.True);
            Assert.That(Valid("F14NCRSquadLeader", "F14SheetSuppliesNCRTrooper"), Is.False);

            // Medical clothing is for medics and garrison troopers only.
            foreach (var medical in new[]
                     {
                         "F14SheetNCRSS14ClothingMaskSterile", "F14SheetNCRClothingHandsMS13Nitrile",
                         "F14SheetNCRClothingHeadHatNCRHelmetMetalMedic", "F14SheetNCRClothingUniformNCRMedicVariant",
                     })
            {
                Assert.That(Valid("F14NCRMedic", medical), Is.True, medical);
                Assert.That(Valid("F14NCRGarrisonTrooper", medical), Is.True, medical);
                Assert.That(Valid("F14NCRTrooper", medical), Is.False, medical);
                Assert.That(Valid("F14NCRBaseCommander", medical), Is.False, medical);
            }

            // The doctor may dress as a medic.
            Assert.That(Valid("F14NCRDoctor", "F14SheetNCRClothingHeadHatNCRHelmetMetalMedic"), Is.True);
            Assert.That(Valid("F14NCRDoctor", "F14SheetNCRClothingUniformNCRMedicVariant"), Is.True);

            // Leather gloves are open to every NCR job.
            Assert.That(Valid("F14NCRTrooper", "F14SheetNCRClothingHandsGlovesLeatherCombat"), Is.True);

            // Every NCR job may wear the pouched vest; the CO dress jacket goes with its posts.
            Assert.That(Valid("F14NCRTrooper", "F14SheetNCRClothingOuterNCRPouchedVestDesert"), Is.True);
            Assert.That(Valid("F14NCRGarrisonTrooper", "F14SheetNCRClothingOuterNCRPouchedVestDesert"), Is.True);
            Assert.That(Valid("F14NCRPlatoonLeader", "F14SheetNCRClothingOuterNCRDressJacketCO"), Is.True);
            Assert.That(Valid("F14NCRBaseCommander", "F14SheetNCRClothingOuterNCRDressJacketCO"), Is.True);
            Assert.That(Valid("F14NCRSquadLeader", "F14SheetNCRClothingOuterNCRDressJacketCO"), Is.False);
            Assert.That(Valid("F14NCRMPAdministrativeOfficer", "F14SheetNCRMPClothingOuterNCRDressJacketCO"),
                Is.True);
            Assert.That(Valid("F14NCRMPNCO", "F14SheetNCRMPClothingOuterNCRDressJacketCO"), Is.False);
        });
    }

    [Test]
    public async Task NcrSheetChoices()
    {
        var protoMan = Pair.Server.ProtoMan;

        List<string> Options(string group) =>
            protoMan.Index<LoadoutGroupPrototype>(group).Loadouts.Select(l => l.Id).ToList();

        // The skirmisher carbine replaced the paratrooper carbine; troopers also get the service rifle,
        // and everyone may take the butchered one.
        Assert.That(Options("F14SheetNCRGarrisonTrooperPrimary"),
            Is.EquivalentTo(new[]
                { "F14SheetNCRWeaponRifle10mmSkirmisher", "F14SheetNCRWeaponRifle556Butchered" }));
        Assert.That(Options("F14SheetNCRTrooperPrimary"),
            Is.EquivalentTo(new[]
            {
                "F14SheetNCRWeaponRifle556Service", "F14SheetNCRWeaponRifle10mmSkirmisher",
                "F14SheetNCRWeaponRifle556Butchered",
            }));

        var removed = new[]
        {
            "F14ClothingNeckCloakNCRSnow", "F14ClothingNeckCloakNCRWoods", "F14ClothingOuterNCRVestPaddedWebDesert",
            "F14ClothingOuterNCRVeteranArmorDesert", "F14WeaponRifle10mmM1Carbine",
        };
        foreach (var group in protoMan.EnumeratePrototypes<LoadoutGroupPrototype>().Where(g => g.SheetSlot != null))
        {
            foreach (var id in group.Loadouts)
            {
                var loadout = protoMan.Index(id);
                var items = loadout.Equipment.Values.Select(e => e.Id)
                    .Concat(loadout.Storage.Values.SelectMany(s => s.Select(e => e.Id)));
                Assert.That(items.Intersect(removed), Is.Empty, $"{group.ID} still offers {id}");
            }
        }

        await Task.CompletedTask;
    }

    [Test]
    public async Task EveryJobSpawnsWithItsDefaultSheet()
    {
        var server = Pair.Server;
        var entMan = server.EntMan;
        var protoMan = server.ProtoMan;
        var map = await Pair.CreateTestMap();

        var roles = protoMan.EnumeratePrototypes<RoleLoadoutPrototype>()
            .Where(r => r.Groups.Any(g => protoMan.Index(g).SheetSlot != null))
            .ToList();
        Assert.That(roles, Has.Count.GreaterThanOrEqualTo(20), "the loadout sheet role loadouts are missing");

        var problems = new List<string>();
        foreach (var role in roles)
        {
            var job = new ProtoId<JobPrototype>(role.ID["Job".Length..]);
            Assert.That(protoMan.HasIndex(job), $"{role.ID} names no job");

            EntityUid mob = default;
            RoleLoadout roleLoadout = default!;
            await server.WaitPost(() =>
            {
                var profile = HumanoidCharacterProfile.RandomWithSpecies("Human");
                roleLoadout = new RoleLoadout(role.ID);
                roleLoadout.SetDefault(profile, null, protoMan);
                profile = profile.WithLoadout(roleLoadout);

                foreach (var groupId in role.Groups)
                {
                    var group = protoMan.Index(groupId);
                    var picked = roleLoadout.SelectedLoadouts.GetValueOrDefault(groupId)?.Count ?? 0;
                    if (picked < group.DefaultSelected)
                        problems.Add($"{job}: {groupId} defaults to {picked} of {group.DefaultSelected} picks");
                }

                mob = entMan.System<StationSpawningSystem>().SpawnPlayerMob(map.GridCoords, job, profile, null);
                entMan.System<LoadoutSheetDeliverySystem>().Deliver(mob, roleLoadout);
            });
            await server.WaitRunTicks(1);
            await server.WaitAssertion(() =>
            {
                var carried = new Dictionary<string, int>();
                Count(entMan, mob, carried);

                var wanted = new Dictionary<string, int>();
                foreach (var pick in roleLoadout.SelectedLoadouts.Values.SelectMany(p => p))
                {
                    var loadout = protoMan.Index(pick.Prototype);
                    foreach (var item in loadout.Equipment.Values.Concat(loadout.Storage.Values.SelectMany(i => i)))
                        wanted[item.Id] = wanted.GetValueOrDefault(item.Id) + 1;
                }

                foreach (var (item, count) in wanted)
                {
                    if (carried.GetValueOrDefault(item) < count)
                        problems.Add($"{job} should carry {count} {item}, has {carried.GetValueOrDefault(item)}");
                }

                var loose = new List<EntityUid>();
                foreach (var parent in new[] { map.Grid.Owner, map.MapUid })
                {
                    var children = entMan.GetComponent<TransformComponent>(parent).ChildEnumerator;
                    while (children.MoveNext(out var child))
                    {
                        if (child != mob && child != map.Grid.Owner)
                            loose.Add(child);
                    }
                }

                foreach (var item in loose)
                    problems.Add($"{job} dropped {entMan.ToPrettyString(item)} on the floor");
                foreach (var item in loose)
                    entMan.DeleteEntity(item);

                entMan.DeleteEntity(mob);
            });
        }

        Assert.That(problems, Is.Empty, string.Join("\n", problems));
    }

    private static string LoadoutSystemJob(string job)
    {
        return "Job" + job;
    }

    private static void Count(IEntityManager entMan, EntityUid uid, Dictionary<string, int> counts)
    {
        var children = entMan.GetComponent<TransformComponent>(uid).ChildEnumerator;
        while (children.MoveNext(out var child))
        {
            if (entMan.GetComponent<MetaDataComponent>(child).EntityPrototype?.ID is { } id)
                counts[id] = counts.GetValueOrDefault(id) + 1;
            Count(entMan, child, counts);
        }
    }
}
