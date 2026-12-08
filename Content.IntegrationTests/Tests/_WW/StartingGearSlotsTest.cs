#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Inventory;
using Content.Shared.Roles;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// Every F14 starting gear names slots that exist in some inventory template. An unknown key (such as Misfits'
/// <c>hands:</c> for the <c>gloves</c> slot) is skipped without an error, so the item silently never spawns.
/// </summary>
public sealed class StartingGearSlotsTest : GameTest
{
    [Test]
    public async Task F14StartingGearUsesRealSlots()
    {
        var protoMan = Pair.Server.ProtoMan;
        var slots = protoMan.EnumeratePrototypes<InventoryTemplatePrototype>()
            .SelectMany(t => t.Slots)
            .Select(s => s.Name)
            .ToHashSet();

        var bad = protoMan.EnumeratePrototypes<StartingGearPrototype>()
            .Where(g => g.ID.StartsWith("F14"))
            .SelectMany(g => g.Equipment.Keys.Where(k => !slots.Contains(k)).Select(k => $"{g.ID}: {k}"))
            .ToList();

        await Pair.Server.WaitAssertion(() => Assert.That(bad, Is.Empty, "starting gear slots no inventory has"));
    }
}
