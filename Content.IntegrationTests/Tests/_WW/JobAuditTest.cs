#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Damage.Components;
using Content.Shared.Item;
using Content.Shared.Item.ItemToggle;
using Content.Shared.Maps;
using Content.Shared.Roles;
using Content.Shared.Spawners.Components;
using Content.Shared.Station.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// 2026-11-29 job audit: no F14 job sits unused, every job has a spawn point, and the NCR Military Police
/// (Administrative Officer, NCO, Enlisted) are whitelisted, with the NCO timelocked behind 10 hours as Enlisted.
/// </summary>
public sealed class JobAuditTest : GameTest
{
    private static readonly ProtoId<JobPrototype> MPAdministrativeOfficer = "F14NCRMPAdministrativeOfficer";
    private static readonly ProtoId<JobPrototype> MPNCO = "F14NCRMPNCO";
    private static readonly ProtoId<JobPrototype> MPEnlisted = "F14NCRMPEnlisted";
    private static readonly EntProtoId CollapsibleBaton = "F14CollapsibleBaton";

    /// <summary>Jobs handed out by ghost roles rather than a map's job list.</summary>
    private static readonly HashSet<string> GhostRoleJobs = new() { "F14BoSEyebot", "F14OSIEyebot" };

    [Test]
    public async Task EveryF14JobIsUsedAndHasASpawnPoint()
    {
        var protoMan = Pair.Server.ProtoMan;
        var factory = Pair.Server.EntMan.ComponentFactory;
        var jobsComp = factory.GetComponentName<StationJobsComponent>();

        var onMaps = new HashSet<string>();
        foreach (var map in protoMan.EnumeratePrototypes<GameMapPrototype>())
        {
            foreach (var station in map.Stations.Values)
            {
                if (station.StationComponentOverrides.TryGetComponent(jobsComp, out var comp))
                    onMaps.UnionWith(((StationJobsComponent) comp).SetupAvailableJobs.Keys.Select(j => j.Id));
            }
        }

        var spawned = new HashSet<string>();
        foreach (var ent in protoMan.EnumeratePrototypes<EntityPrototype>())
        {
            if (!ent.Abstract && ent.TryGetComponent<SpawnPointComponent>(out var spawn, factory) && spawn.Job is { } job)
                spawned.Add(job.Id);
        }

        var f14 = protoMan.EnumeratePrototypes<JobPrototype>().Where(j => j.ID.StartsWith("F14")).Select(j => j.ID).ToList();
        await Pair.Server.WaitAssertion(() =>
        {
            Assert.That(f14.Where(j => !GhostRoleJobs.Contains(j) && !onMaps.Contains(j)), Is.Empty, "F14 jobs no map uses");
            Assert.That(f14.Where(j => !GhostRoleJobs.Contains(j) && !spawned.Contains(j)), Is.Empty, "F14 jobs without a spawn point prototype");
        });
    }

    [Test]
    public async Task MilitaryPoliceLeadersAreWhitelistedAndTheNCOIsTimelocked()
    {
        var protoMan = Pair.Server.ProtoMan;
        await Pair.Server.WaitAssertion(() =>
        {
            foreach (var id in new[] { MPAdministrativeOfficer, MPNCO })
            {
                Assert.That(protoMan.Index(id).Whitelisted, $"{id} isn't whitelisted");
            }

            Assert.That(protoMan.Index(MPEnlisted).Whitelisted, Is.False, "MP Enlisted should be open to everyone");

            var roles = Pair.Server.EntMan.System<SharedRoleSystem>();
            var timelock = roles.GetRoleRequirements(MPNCO)!.OfType<RoleTimeRequirement>().Single();
            Assert.That(timelock.Role.Id, Is.EqualTo(protoMan.Index(MPEnlisted).PlayTimeTracker));
            Assert.That(timelock.Time.TotalHours, Is.EqualTo(10));
        });
    }

    [Test]
    public async Task CollapsibleBatonExtends()
    {
        var server = Pair.Server;
        var entMan = server.EntMan;
        var map = await Pair.CreateTestMap();

        EntityUid baton = default;
        await server.WaitPost(() => baton = entMan.SpawnEntity(CollapsibleBaton, map.GridCoords));

        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.GetComponent<ItemComponent>(baton).Size.Id, Is.EqualTo("Small"));
            Assert.That(entMan.HasComponent<StaminaDamageOnHitComponent>(baton), Is.False, "the folded baton stuns");

            Assert.That(entMan.System<ItemToggleSystem>().TryActivate(baton, predicted: false));
            Assert.That(entMan.GetComponent<ItemComponent>(baton).Size.Id, Is.EqualTo("Normal"));
            Assert.That(entMan.HasComponent<StaminaDamageOnHitComponent>(baton), "the extended baton doesn't stun");
        });
    }
}
