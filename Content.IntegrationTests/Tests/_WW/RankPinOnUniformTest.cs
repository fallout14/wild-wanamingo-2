#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.Server._Misfits.NCRRankPin;
using Content.Server._Misfits.RankTitle;
using Content.Shared.Inventory;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Content.Shared.Station.Systems;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// NCR rank pins are pinned to the uniform, so a cloak or mantle on the neck doesn't push the pin off, chat prefixes
/// and the faction roster still find it, and a promotion's new pin takes the old one's place.
/// </summary>
[TestOf(typeof(NCRRankPinSpawnSystem))]
public sealed class RankPinOnUniformTest : GameTest
{
    private static readonly ProtoId<JobPrototype> Trooper = "F14NCRTrooper";
    private static readonly EntProtoId Cloak = "F14ClothingNeckCloakNCR";
    private static readonly EntProtoId Private = "F14ClothingNeckPinNCRPrivate";
    private static readonly EntProtoId Corporal = "F14ClothingNeckPinNCRCorporal";

    [Test]
    public async Task PinGoesOnTheUniformAndLeavesTheNeck()
    {
        var server = Pair.Server;
        var entMan = server.EntMan;
        var map = await Pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var inventory = entMan.System<InventorySystem>();
            var pins = entMan.System<NCRRankPinSpawnSystem>();
            var ranks = entMan.System<RankTitleSystem>();
            var containers = entMan.System<SharedContainerSystem>();

            var profile = HumanoidCharacterProfile.RandomWithSpecies("Human");
            var mob = entMan.System<StationSpawningSystem>().SpawnPlayerMob(map.GridCoords, Trooper, profile, null);
            var cloak = entMan.SpawnEntity(Cloak, map.GridCoords);
            Assert.That(inventory.TryEquip(mob, cloak, "neck", silent: true, force: true));

            var pin = entMan.SpawnEntity(Private, map.GridCoords);
            Assert.That(pins.PlaceRankPin(mob, pin), "the rank pin found no place");
            Assert.That(inventory.TryGetSlotEntity(mob, "jumpsuit", out var uniform));
            Assert.That(containers.TryGetContainingContainer(pin, out var container) && container.Owner == uniform,
                "the rank pin should be on the uniform");
            Assert.That(inventory.TryGetSlotEntity(mob, "neck", out var neck) && neck == cloak,
                "the cloak should stay on the neck");
            Assert.That(ranks.TryGetRankPin(mob, out var found) && found == pin, "the worn rank pin isn't found");

            // A promotion deletes the old pin and pins the new one in its place.
            entMan.DeleteEntity(pin);
            var promoted = entMan.SpawnEntity(Corporal, map.GridCoords);
            Assert.That(pins.PlaceRankPin(mob, promoted));
            Assert.That(ranks.TryGetRankPin(mob, out found) && found == promoted);
            Assert.That(containers.TryGetContainingContainer(promoted, out container) && container.Owner == uniform);

            entMan.DeleteEntity(mob);
        });
    }
}
