#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Shared._WW.Roles;
using Content.Shared.Roles;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// Job tiers only name real jobs, each job sits in one tier at most, and a tier's jobs share a department (the row
/// is drawn inside the department).
/// </summary>
[TestOf(typeof(JobTierPrototype))]
public sealed class JobTierTest : GameTest
{
    [Test]
    public async Task TiersAreConsistent()
    {
        var protoMan = Pair.Server.ProtoMan;
        await Pair.Server.WaitAssertion(() =>
        {
            var seen = new Dictionary<string, string>();
            var departments = protoMan.EnumeratePrototypes<DepartmentPrototype>().ToList();
            Assert.Multiple(() =>
            {
                foreach (var tier in protoMan.EnumeratePrototypes<JobTierPrototype>())
                {
                    Assert.That(tier.Jobs, Has.Count.GreaterThanOrEqualTo(2), $"{tier.ID} has under two jobs");
                    foreach (var job in tier.Jobs)
                    {
                        Assert.That(protoMan.HasIndex(job), $"{tier.ID} names missing job {job}");
                        Assert.That(seen.TryAdd(job.Id, tier.ID), $"{job} is in {seen.GetValueOrDefault(job.Id)} and {tier.ID}");
                    }

                    var homes = tier.Jobs.Select(j => departments.FirstOrDefault(d => d.Roles.Contains(j))?.ID)
                        .Distinct().ToList();
                    Assert.That(homes, Has.Count.EqualTo(1), $"{tier.ID} spans departments {string.Join(", ", homes)}");
                }
            });
        });
    }
}
