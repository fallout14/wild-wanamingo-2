#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Shared._WW.Roles;
using Content.Shared.Humanoid;
using Content.Shared.Preferences;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Roles;
using Content.Shared.Slippery;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// Who may wear what in the Legion, who may join it, and which boots the NCR's jobs get.
/// </summary>
[TestOf(typeof(SexRequirement))]
public sealed class LegionLoadoutTest : GameTest
{
    private const string LegionJob = "F14CaesarLegion";
    private const string NcrBoots = "F14ClothingBootsLeatherCombatFilled";

    private static readonly EntProtoId LegionBoots = "F14ClothingBootsLegion";
    private static readonly EntProtoId Kaligi = "F14ClothingShoesKaligi";
    private static readonly ProtoId<DepartmentPrototype> Ncr = "F14NCR";
    private static readonly ProtoId<DepartmentPrototype> Rangers = "F14NCRRangers";

    /// <summary>
    /// The only armor each Legion job may take.
    /// </summary>
    private static readonly Dictionary<string, string> Armor = new()
    {
        ["RecruitLegionary"] = "F14ClothingOuterLegionnaireRecruitArmor",
        ["Auxilia"] = "F14ClothingOuterLegionnaireRecruitArmor",
        ["PrimeLegionary"] = "F14ClothingOuterLegionnaireVeteranArmor",
        ["VeteranLegionary"] = "F14ClothingOuterLegionnaireVeteranArmor",
        ["Explorer"] = "F14ClothingOuterLegionnaireExplorerArmor",
        ["Houndmaster"] = "F14ClothingLegionReconArmor",
        ["Forgemaster"] = "F14ClothingOuterForgemasterApron",
        ["Decanus"] = "F14ClothingOuterDeanLegionnairePrimeArmor",
        ["Vexillarius"] = "F14ClothingOuterLegionnaireVexillariusArmor",
        ["Centurion"] = "F14ClothingOuterCenturionArmor",
    };

    private List<string> Options(string job, string slot)
    {
        var protoMan = Pair.Server.ProtoMan;
        var profile = HumanoidCharacterProfile.RandomWithSpecies("Human");
        var role = new RoleLoadout("Job" + job);
        return protoMan.Index(role.Role).Groups
            .Select(g => protoMan.Index(g))
            .Where(g => g.SheetSlot == slot)
            .SelectMany(g => g.Loadouts)
            .Where(l => role.IsValid(profile, null, l, IoCManager.Instance!, out _))
            .Select(l => protoMan.Index(l).Equipment[slot].Id)
            .ToList();
    }

    private string? Worn(string job, string slot)
    {
        var protoMan = Pair.Server.ProtoMan;
        var gear = protoMan.Index(protoMan.Index<JobPrototype>(job).StartingGear!.Value);
        return gear.Equipment.TryGetValue(slot, out var item) ? item.Id : null;
    }

    [Test]
    public async Task LegionJobsKeepToTheirOwnGear()
    {
        await Pair.Server.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                foreach (var (name, armor) in Armor)
                {
                    var job = LegionJob + name;
                    Assert.That(Options(job, "outerClothing"), Is.EqualTo(new[] { armor }), job);
                    Assert.That(Worn(job, "outerClothing"), Is.EqualTo(armor), job);

                    var houndmaster = name == "Houndmaster";
                    Assert.That(Options(job, "neck").Any(), Is.EqualTo(houndmaster), $"{job} neck options");
                    Assert.That(Worn(job, "neck") != null, Is.EqualTo(houndmaster), $"{job} neck item");
                    Assert.That(Options(job, "mask").Any(), Is.EqualTo(name is "Decanus" or "Centurion"), $"{job} masks");
                    Assert.That(Options(job, "eyes").Contains("F14ClothingEyesNightVisionGoggles"),
                        Is.EqualTo(name == "Explorer"), $"{job} night vision");
                    Assert.That(Options(job, "shoes").Contains("F14ClothingShoesKaligi"),
                        Is.EqualTo(name == "Auxilia"), $"{job} kaligi");
                    Assert.That(Options(job, "shoes").Contains("F14ClothingBootsLegion"),
                        Is.EqualTo(name != "Auxilia"), $"{job} boots");

                    var bags = Options(job, "back");
                    Assert.That(bags, Does.Contain("F14MarchingSatchel").And.Contain("F14ClothingBackpackTrekker"), job);
                    Assert.That(bags.Where(b => b.Contains("NCR", StringComparison.OrdinalIgnoreCase)), Is.Empty, job);
                }

                Assert.That(Worn(LegionJob + "Auxilia", "shoes"), Is.EqualTo("F14ClothingShoesKaligi"));
                Assert.That(Worn(LegionJob + "PrimeLegionary", "head"), Is.EqualTo("F14ClothingHeadHatLightBaseballHelmet"));
            });

            var protoMan = Pair.Server.ProtoMan;
            var factory = Pair.Server.EntMan.ComponentFactory;
            Assert.That(protoMan.Index(LegionBoots).TryGetComponent<NoSlipComponent>(out _, factory));
            Assert.That(protoMan.Index(Kaligi).TryGetComponent<NoSlipComponent>(out _, factory),
                Is.False);
        });
    }

    [Test]
    public async Task LegionTakesHumansAndMostlyMen()
    {
        await Pair.Server.WaitAssertion(() =>
        {
            var protoMan = Pair.Server.ProtoMan;
            var times = new Dictionary<string, TimeSpan>();

            bool Allowed(JobPrototype job, string species, Sex sex)
            {
                return JobRequirements.TryRequirementsMet(job, times, out _, Pair.Server.EntMan, protoMan,
                    HumanoidCharacterProfile.RandomWithSpecies(species).WithSex(sex));
            }

            foreach (var name in Armor.Keys.Append("Slave"))
            {
                var job = protoMan.Index<JobPrototype>(LegionJob + name);
                Assert.That(Allowed(job, "Human", Sex.Male), Is.True, job.ID);
                Assert.That(Allowed(job, "Human", Sex.Female), Is.EqualTo(name is "Auxilia" or "Slave"), job.ID);
                Assert.That(Allowed(job, "F14Ghoul", Sex.Male), Is.False, job.ID);
            }
        });
    }

    [Test]
    public async Task OnlyTheGarrisonTrooperWearsPlainLeatherBoots()
    {
        await Pair.Server.WaitAssertion(() =>
        {
            var protoMan = Pair.Server.ProtoMan;
            Assert.That(Options("F14NCRGarrisonTrooper", "shoes"), Is.EqualTo(new[] { "F14ClothingBootsLeatherFilled" }));
            Assert.That(Worn("F14NCRGarrisonTrooper", "shoes"), Is.EqualTo("F14ClothingBootsLeatherFilled"));

            var jobs = protoMan.Index(Ncr).Roles
                .Concat(protoMan.Index(Rangers).Roles)
                .Where(j => j != "F14NCRGarrisonTrooper");
            foreach (var job in jobs)
            {
                Assert.That(Worn(job, "shoes"), Is.EqualTo(NcrBoots), job.Id);
                Assert.That(Options(job, "shoes"), Does.Contain(NcrBoots), job.Id);
            }
        });
    }

    [Test]
    public async Task LegionHasTheTenMillimeterAndNcrTheGreaseGun()
    {
        await Pair.Server.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                Assert.That(Guns("F14CaesarLegionPrimeLegionary"),
                    Does.Contain("F14WeaponSMG10mm").And.Not.Contain("F14WeaponSMG45GreaseGun"));
                Assert.That(Guns("F14NCRMedic"),
                    Does.Contain("F14WeaponSMG45GreaseGun").And.Not.Contain("F14WeaponSMG10mm"));
            });
        });
        return;

        List<string> Guns(string job)
        {
            var protoMan = Pair.Server.ProtoMan;
            return protoMan.Index(new RoleLoadout("Job" + job).Role).Groups
                .SelectMany(g => protoMan.Index(g).Loadouts)
                .SelectMany(l => protoMan.Index(l).Storage.Values.SelectMany(i => i))
                .Select(i => i.Id)
                .ToList();
        }
    }
}
