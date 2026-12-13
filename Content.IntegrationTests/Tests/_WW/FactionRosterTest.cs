#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server._WW.Roles;
using Content.Shared._WW.Roles;
using Content.Shared.Roles;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// Faction rosters only hand out whitelisted jobs of their own department, and every job given a roster can do
/// something with it.
/// </summary>
[TestOf(typeof(FactionRosterSystem))]
public sealed class FactionRosterTest : GameTest
{
    [Test]
    public async Task RostersAreConsistent()
    {
        var protoMan = Pair.Server.ProtoMan;
        var factory = Pair.Server.EntMan.ComponentFactory;
        await Pair.Server.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                foreach (var roster in protoMan.EnumeratePrototypes<FactionRosterPrototype>())
                {
                    var department = protoMan.Index(roster.Department);
                    foreach (var rank in roster.Ranks)
                    {
                        Assert.That(protoMan.Index(rank).Whitelisted, $"{roster.ID} rank {rank} is not whitelisted");
                        Assert.That(department.Roles, Does.Contain(rank), $"{roster.ID} rank {rank} is outside {department.ID}");
                    }

                    foreach (var job in roster.Command.Concat(roster.PinManagers))
                    {
                        Assert.That(protoMan.HasIndex(job), $"{roster.ID} names missing job {job}");
                    }
                }

                foreach (var job in protoMan.EnumeratePrototypes<JobPrototype>())
                {
                    foreach (var special in job.Special.OfType<Content.Server.Jobs.AddComponentSpecial>())
                    {
                        if (!special.Components.TryGetComponent(factory.GetComponentName<FactionRosterComponent>(), out var comp))
                            continue;

                        var roster = protoMan.Index(((FactionRosterComponent) comp).Roster);
                        var useful = roster.Command.Contains(job.ID) || roster.Ranks.IndexOf(job.ID) > 0
                            || roster.PinManagers.Contains(job.ID);
                        Assert.That(useful, $"{job.ID} gets the {roster.ID} roster but can change nothing on it");
                    }
                }
            });
        });
    }
}
