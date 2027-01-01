#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.Server.Maps;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.Maps;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Content.Shared.Station.Components;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// The default job is Townie, not Wizden's Passenger: new characters, the lobby's fallback job and the WW maps agree on it.
/// </summary>
[TestFixture]
public sealed class DefaultJobTest : GameTest
{
    private static readonly ProtoId<JobPrototype> Townie = "F14Townie";

    [Test]
    public void NewCharactersDefaultToTownie()
    {
        var server = Pair.Server;
        var profile = new HumanoidCharacterProfile();

        Assert.Multiple(() =>
        {
            Assert.That(GameTicker.FallbackOverflowJob, Is.EqualTo(Townie));
            Assert.That(server.ProtoMan.Index(Townie).Name, Is.EqualTo(GameTicker.FallbackOverflowJobName));
            Assert.That(CCVars.NewCharacterJobs.DefaultValue, Is.EqualTo(Townie.Id));
            Assert.That(profile.JobPriorities[Townie], Is.EqualTo(JobPriority.High));
        });
    }

    [TestCase("F14TestMap")]
    [TestCase("Yuma")]
    public void MapHasUnlimitedTownies(string mapId)
    {
        var server = Pair.Server;
        var map = server.ProtoMan.Index<GameMapPrototype>(mapId);
        var name = server.EntMan.ComponentFactory.GetComponentName<StationJobsComponent>();

        foreach (var station in map.Stations.Values)
        {
            Assert.That(station.StationComponentOverrides.TryGetComponent(name, out var comp));
            var slots = ((StationJobsComponent) comp!).SetupAvailableJobs;

            Assert.That(slots.ContainsKey(Townie));
            Assert.That(slots[Townie], Is.All.EqualTo(-1), "-1 makes it the overflow job");
        }
    }
}
