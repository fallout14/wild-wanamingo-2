#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Doors.Components;
using Robust.Client.GameObjects;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// Fallout doors only play an opening or closing animation when their sprite has that state. Many N14 and MS13
/// door sprites have just open and closed; with SS14's default animation time they drew a missing state and
/// jumped half a tile while opening.
/// </summary>
[TestFixture]
public sealed class DoorAnimationStatesTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, PreloadClientResources = true };

    private const string FalloutIdPrefix = "F14";

    /// <summary>
    /// Every F14 door with a non-zero opening or closing animation time has the matching state in its sprite.
    /// </summary>
    [Test]
    public async Task AnimatedDoorsHaveAnimationStates()
    {
        var client = Pair.Client;
        var protoMan = client.ResolveDependency<IPrototypeManager>();
        var componentFactory = client.ResolveDependency<IComponentFactory>();

        await client.WaitAssertion(() =>
        {
            var doors = protoMan.EnumeratePrototypes<EntityPrototype>()
                .Where(p => !p.Abstract && p.ID.StartsWith(FalloutIdPrefix, StringComparison.Ordinal))
                .Where(p => p.HasComp<DoorComponent>(componentFactory))
                .OrderBy(p => p.ID)
                .ToList();

            Assert.That(doors, Is.Not.Empty, "No Fallout doors are loaded.");

            Assert.Multiple(() =>
            {
                foreach (var proto in doors)
                {
                    Assert.That(proto.TryComp<DoorComponent>(out var door, componentFactory));
                    if (!proto.TryComp<SpriteComponent>(out var sprite, componentFactory) || sprite.BaseRSI is not { } rsi)
                        continue;

                    CheckState(proto.ID, rsi, door!.OpeningSpriteState, door.OpeningAnimationTime, "openingAnimationTime");
                    CheckState(proto.ID, rsi, door.ClosingSpriteState, door.ClosingAnimationTime, "closingAnimationTime");
                }
            });
        });
    }

    private static void CheckState(
        string doorId,
        Robust.Client.Graphics.RSI rsi,
        string? state,
        TimeSpan animationTime,
        string fieldName)
    {
        if (state == null || animationTime <= TimeSpan.Zero)
            return;

        Assert.That(rsi.TryGetState(state, out _),
            $"{doorId} animates for {animationTime.TotalSeconds} s but {rsi.Path} has no '{state}' state; "
            + $"set {fieldName}: 0 or add the state.");
    }
}
