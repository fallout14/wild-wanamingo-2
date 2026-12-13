#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Preferences;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Roles;
using Content.Shared.Station.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// Yuma's NCR, Ranger, MP and Legion issue kits are picked on the Loadout tab
/// (Resources/Prototypes/_WW/Loadouts/yuma_issue_kits.yml). Spawning each job with each pick hands over that kit box,
/// and nothing from the job's gear lands on the floor. YumaNcrKitTest checks what the boxes give.
/// </summary>
[TestOf(typeof(LoadoutPrototype))]
public sealed class YumaIssueKitLoadoutTest : GameTest
{
    private const string GroupPrefix = "F14IssueKit";

    [Test]
    public async Task EveryIssueKitArrivesWithTheJob()
    {
        var server = Pair.Server;
        var entMan = server.EntMan;
        var protoMan = server.ProtoMan;
        var map = await Pair.CreateTestMap();

        var roles = protoMan.EnumeratePrototypes<RoleLoadoutPrototype>()
            .Where(r => r.Groups.Any(g => g.Id.StartsWith(GroupPrefix)))
            .ToList();
        Assert.That(roles, Has.Count.GreaterThanOrEqualTo(20), "the Yuma issue kit loadouts are missing");

        var problems = new List<string>();
        foreach (var role in roles)
        {
            var job = new ProtoId<JobPrototype>(role.ID["Job".Length..]);
            Assert.That(protoMan.HasIndex(job), $"{role.ID} names no job");
            var group = protoMan.Index(role.Groups.First(g => g.Id.StartsWith(GroupPrefix)));

            foreach (var loadoutId in group.Loadouts)
            {
                var loadout = protoMan.Index(loadoutId);
                EntityUid mob = default;
                await server.WaitPost(() =>
                {
                    var roleLoadout = new RoleLoadout(role.ID);
                    roleLoadout.SelectedLoadouts[group.ID] = new List<Loadout> { new() { Prototype = loadoutId } };
                    var profile = HumanoidCharacterProfile.RandomWithSpecies("Human").WithLoadout(roleLoadout);
                    mob = entMan.System<StationSpawningSystem>().SpawnPlayerMob(map.GridCoords, job, profile, null);
                });
                await server.WaitRunTicks(1);
                await server.WaitAssertion(() =>
                {
                    var carried = new Dictionary<string, int>();
                    Count(entMan, mob, carried);

                    foreach (var box in loadout.Inhand)
                    {
                        if (carried.GetValueOrDefault(box.Id) < 1)
                            problems.Add($"{job} with {loadoutId} should hold {box.Id}");
                    }

                    // Wizden leaves anything it can't equip or fit in the backpack where the mob stands (grid or map).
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
                        problems.Add($"{job} with {loadoutId} dropped {entMan.ToPrettyString(item)} on the floor");
                    foreach (var item in loose)
                        entMan.DeleteEntity(item);

                    entMan.DeleteEntity(mob);
                });
            }
        }

        Assert.That(problems, Is.Empty, string.Join("\n", problems));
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
