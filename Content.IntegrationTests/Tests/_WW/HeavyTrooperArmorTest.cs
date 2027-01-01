#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Pair;
using Content.Server.Players.PlayTimeTracking;
using Content.Shared._Misfits.NCRRankPin;
using Content.Shared._WW.Loadouts;
using Content.Shared.Preferences;
using Content.Shared.Preferences.Loadouts;
using Robust.Shared.IoC;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// The Heavy Trooper's own T-45 opens on the loadout sheet at Specialist, 40 hours into the job.
/// </summary>
[TestOf(typeof(RankUnlockLoadoutEffect))]
public sealed class HeavyTrooperArmorTest : GameTest
{
    private static readonly ProtoId<NCRRankPinProgressionPrototype> Ranks = "F14NCRHeavyTrooperRankPins";

    /// <inheritdoc/>
    public override PoolSettings PoolSettings => new() { Connected = true, Destructive = true };

    [Test]
    public async Task ArmorUnlocksAtSpecialist()
    {
        var server = Pair.Server;
        await server.WaitAssertion(() =>
        {
            AddHours(39);
            Assert.That(Valid(), Is.False);
            AddHours(1);
            Assert.That(Valid(), Is.True);
        });
        return;

        void AddHours(int hours)
        {
            server.ResolveDependency<PlayTimeTrackingManager>()
                .AddTimeToTracker(Pair.Player!, server.ProtoMan.Index(Ranks).Tracker, TimeSpan.FromHours(hours));
        }

        bool Valid()
        {
            var profile = HumanoidCharacterProfile.RandomWithSpecies("Human");
            return new RoleLoadout("JobF14NCRHeavyTrooper").IsValid(profile, Pair.Player,
                "F14SheetNCRHeavyTrooperSalvagedPowerArmorT45", IoCManager.Instance!, out _);
        }
    }
}
