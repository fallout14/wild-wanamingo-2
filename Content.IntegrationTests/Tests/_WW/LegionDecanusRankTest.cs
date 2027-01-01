#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Pair;
using Content.Server._WW.Roles;
using Content.Server.Access.Systems;
using Content.Server.Players.PlayTimeTracking;
using Content.Shared._Misfits.NCRRankPin;
using Content.Shared._WW.Loadouts;
using Content.Shared.GameTicking;
using Content.Shared.Preferences;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Roles;
using Content.Shared.Station.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// The Decanus is the only Legion job with ranks to pick. Each rank unlocks with playtime, opens its helmet and
/// tunic on the loadout sheet (the armor is the same for all three), and goes on the medallion at spawn.
/// </summary>
[TestOf(typeof(RankUnlockLoadoutEffect))]
public sealed class LegionDecanusRankTest : GameTest
{
    private static readonly ProtoId<NCRRankPinProgressionPrototype> Ranks = "F14LegionDecanusRanks";
    private static readonly ProtoId<DepartmentPrototype> Legion = "F14CaesarLegion";
    private static readonly ProtoId<JobPrototype> Decanus = "F14CaesarLegionDecanus";
    private static readonly ProtoId<JobPrototype> Centurion = "F14CaesarLegionCenturion";

    private static readonly string[] RecruitSet =
    {
        "F14SheetLegionClothingHeadHatDeanRecruitHelmet", "F14SheetLegionClothingUniformJumpsuitDecanusRecruit",
        "F14SheetLegionClothingOuterDeanLegionnairePrimeArmor",
    };

    private static readonly string[] PrimeSet =
    {
        "F14SheetLegionClothingHeadHatDecanusPrimeHelmet", "F14SheetLegionClothingUniformJumpsuitDecanusPrime",
    };

    private static readonly string[] VeteranSet =
    {
        "F14SheetLegionClothingHeadHatDecanusVeteranHelmet", "F14SheetLegionClothingUniformJumpsuitDecanusVeteran",
        "F14SheetLegionClothingBootsDecanusVeteran",
    };

    /// <inheritdoc/>
    public override PoolSettings PoolSettings => new() { Connected = true, DummyTicker = false, InLobby = true, Destructive = true };

    [Test]
    public async Task OnlyDecanusPicksARank()
    {
        await Pair.Server.WaitAssertion(() =>
        {
            var protoMan = Pair.Server.ProtoMan;
            var legion = protoMan.Index(Legion).Roles;
            var ranked = protoMan.EnumeratePrototypes<NCRRankPinProgressionPrototype>()
                .SelectMany(p => p.Jobs)
                .Where(j => legion.Contains(j));
            Assert.That(ranked, Is.EqualTo(new[] { Decanus }));
            Assert.That(protoMan.Index(Ranks).Thresholds.Select(t => t.Entity.Id),
                Is.EqualTo(new[] { "F14RankDecanusRecruit", "F14RankDecanusPrime", "F14RankDecanusVeteran" }));
        });
    }

    [Test]
    public async Task EachRankUnlocksItsSetAndIsStamped()
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            CheckRank("Rec. Dec.", RecruitSet, PrimeSet.Concat(VeteranSet).ToArray());
            AddHours(20);
            CheckRank("Pr. Dec.", RecruitSet.Concat(PrimeSet).ToArray(), VeteranSet);
            AddHours(20);
            CheckRank("Vet. Dec.", RecruitSet.Concat(PrimeSet).Concat(VeteranSet).ToArray(), []);

            // The sets stay with the Decanus, even for the Centurion.
            foreach (var loadout in RecruitSet.Concat(PrimeSet).Concat(VeteranSet))
                Assert.That(Valid(Centurion, loadout), Is.False, loadout);
        });
        return;

        void AddHours(int hours)
        {
            server.ResolveDependency<PlayTimeTrackingManager>()
                .AddTimeToTracker(Pair.Player!, server.ProtoMan.Index(Ranks).Tracker, TimeSpan.FromHours(hours));
        }

        bool Valid(ProtoId<JobPrototype> job, string loadout)
        {
            var profile = HumanoidCharacterProfile.RandomWithSpecies("Human");
            return new RoleLoadout("Job" + job.Id).IsValid(profile, Pair.Player, loadout, IoCManager.Instance!, out _);
        }

        void CheckRank(string prefix, string[] open, string[] locked)
        {
            foreach (var loadout in open)
                Assert.That(Valid(Decanus, loadout), Is.True, $"{prefix} can't take {loadout}");
            foreach (var loadout in locked)
                Assert.That(Valid(Decanus, loadout), Is.False, $"{prefix} can already take {loadout}");

            var entMan = server.EntMan;
            var profile = HumanoidCharacterProfile.RandomWithSpecies("Human");
            var mob = entMan.System<StationSpawningSystem>().SpawnPlayerMob(map.GridCoords, Decanus, profile, null);
            entMan.EventBus.RaiseEvent(EventSource.Local,
                new PlayerSpawnCompleteEvent(mob, Pair.Player!, Decanus, false, true, 1, EntityUid.Invalid, profile));

            Assert.That(entMan.System<IdCardSystem>().TryFindIdCard(mob, out var id));
            Assert.That(entMan.GetComponent<FactionRankIdComponent>(id).Prefix, Is.EqualTo(prefix));
            entMan.DeleteEntity(mob);
        }
    }
}
