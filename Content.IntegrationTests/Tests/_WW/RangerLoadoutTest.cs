#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.Players.JobWhitelist;
using Content.Shared._WW.Loadouts;
using Content.Shared.CCVar;
using Content.Shared.Preferences;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Roles;
using Robust.Shared.IoC;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// The Rangers' weapons, the veteran clothes a whitelisted Ranger may wear, and the NCR's melee weapons.
/// </summary>
[TestOf(typeof(GearRankLoadoutEffect))]
public sealed class RangerLoadoutTest : GameTest
{
    private const string Ranger = "F14NCRRanger";

    private static readonly ProtoId<JobPrototype> Veteran = "F14NCRVeteranRanger";
    private static readonly ProtoId<DepartmentPrototype> Ncr = "F14NCR";

    private static readonly string[] Melee =
    {
        "F14KnifeBowie", "F14Hatchet", "F14MeleeHandsBrassKnuckle", "F14MeleeHandsSpikedBrassKnuckle",
    };

    private static readonly string[] VeteranClothes =
    {
        "F14ClothingOuterVetRangerRiotArmor", "F14ClothingOuterRangerElite", "F14ClothingHeadHatRangerHelmetDesert",
        "F14ClothingMaskGasRanger", "F14ClothingUniformRangerVeteran", "F14ClothingNeckRangerDuster",
    };

    private static readonly string[] VeteranWeapons =
    {
        "F14WeaponRifle556Marksman", "F14WeaponLauncherGrenade", "F14WeaponSniper50AntiMateriel",
        "F14ClothingBeltRevolvervetfilled",
    };

    public override PoolSettings PoolSettings => new() { Connected = true, Dirty = true };

    /// <summary>
    /// Everything the job may take right now.
    /// </summary>
    private HashSet<string> Items(string job, ICommonSession? session)
    {
        var protoMan = Pair.Server.ProtoMan;
        var profile = HumanoidCharacterProfile.RandomWithSpecies("Human");
        var role = new RoleLoadout("Job" + job);
        return protoMan.Index(role.Role).Groups
            .SelectMany(g => protoMan.Index(g).Loadouts)
            .Where(l => role.IsValid(profile, session, l, IoCManager.Instance!, out _))
            .Select(l => protoMan.Index(l))
            .SelectMany(l => l.Equipment.Values.Concat(l.Storage.Values.SelectMany(i => i)))
            .Select(i => i.Id)
            .ToHashSet();
    }

    [Test]
    public async Task VeteranClothesNeedTheWhitelist()
    {
        var server = Pair.Server;
        await server.WaitAssertion(() =>
        {
            server.CfgMan.SetCVar(CCVars.GameRoleWhitelist, true);
            var whitelists = server.ResolveDependency<JobWhitelistManager>();
            var session = Pair.Player!;

            var before = Items(Ranger, session);
            Assert.That(before.Intersect(VeteranClothes), Is.Empty);
            Assert.That(before, Does.Contain("F14WeaponSniper4570BrushGun").And.Contain("F14WeaponShotgunRiot"));

            whitelists.AddWhitelist(session.UserId, Veteran);
            var after = Items(Ranger, session);
            Assert.That(VeteranClothes.Except(after), Is.Empty);
            Assert.That(after.Intersect(VeteranWeapons), Is.Empty, "the veteran's weapons stay with the veteran");

            // The whitelist opens nothing to jobs outside the Rangers.
            Assert.That(Items("F14NCRTrooper", session).Intersect(VeteranClothes), Is.Empty);
            whitelists.RemoveWhitelist(session.UserId, Veteran);
        });
    }

    [Test]
    public async Task ArmyAndRangersGetTheMeleeWeapons()
    {
        await Pair.Server.WaitAssertion(() =>
        {
            var jobs = Pair.Server.ProtoMan.Index(Ncr).Roles
                .Select(j => j.Id)
                .Where(j => !j.StartsWith("F14NCRMP"))
                .Append(Ranger)
                .Append(Veteran.Id);
            foreach (var job in jobs)
            {
                Assert.That(Melee.Except(Items(job, null)), Is.Empty, job);
            }
        });
    }
}
