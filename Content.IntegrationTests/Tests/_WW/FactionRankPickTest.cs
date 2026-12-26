#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Pair;
using Content.Server._WW.Roles;
using Content.Server.Database;
using Content.Server.Preferences.Managers;
using Content.Shared._Misfits.NCRRankPin;
using Content.Shared.Roles;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// The lobby's rank picker: only unlocked ranks can be picked, picks are kept per character slot, a promotion moves
/// them up, and the client is told where it stands.
/// </summary>
[TestOf(typeof(FactionRankSystem))]
public sealed class FactionRankPickTest : GameTest
{
    private static readonly ProtoId<NCRRankPinProgressionPrototype> Trooper = "F14NCRTrooperRankPins";
    private static readonly ProtoId<NCRRankPinProgressionPrototype> HeavyTrooper = "F14NCRHeavyTrooperRankPins";
    private static readonly ProtoId<JobPrototype> HeavyTrooperJob = "F14NCRHeavyTrooper";

    /// <inheritdoc/>
    public override PoolSettings PoolSettings => new() { Connected = true, DummyTicker = false, InLobby = true };

    [Test]
    public async Task PicksAreCheckedAndKeptPerCharacter()
    {
        var server = Pair.Server;
        var user = new NetUserId(Guid.NewGuid());

        await server.WaitAssertion(() =>
        {
            var ranks = server.EntMan.System<FactionRankSystem>();
            var progression = server.ProtoMan.Index(Trooper);
            string Pin(int index) => progression.Thresholds[index].Entity.Id;

            // Without a pick, the highest rank earned.
            Assert.That(ranks.PickThreshold(progression, user, 2, 0, out _), Is.EqualTo(2));

            Assert.That(ranks.TrySetPick(progression, user, 0, Pin(3), 2), Is.False, "a locked rank was picked");
            Assert.That(ranks.TrySetPick(progression, user, 0, "F14ClothingNeckPinNCRCaptain", 2), Is.False,
                "another job's rank was picked");
            Assert.That(ranks.PickThreshold(progression, user, 2, 0, out _), Is.EqualTo(2));

            Assert.That(ranks.TrySetPick(progression, user, 0, Pin(1), 2), Is.True);
            Assert.That(ranks.PickThreshold(progression, user, 2, 0, out _), Is.EqualTo(1));
            Assert.That(ranks.PickThreshold(progression, user, 2, 1, out _), Is.EqualTo(2), "another character changed");
            Assert.That(ranks.PickThreshold(progression, user, 0, 0, out _), Is.EqualTo(0), "a pick beat the rank earned");

            // A promotion takes the pick along.
            ranks.SetOverride(user, progression.ID, Pin(2), false, "test");
            Assert.That(ranks.GetHeld(progression, user, 0, 2), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task HeavyTrooperStopsAtSpecialist()
    {
        await Pair.Server.WaitAssertion(() =>
        {
            Assert.That(Pair.Server.ProtoMan.Index(HeavyTrooper).Thresholds.Select(t => t.Entity.Id), Is.EqualTo(new[]
            {
                "F14ClothingNeckPinNCRPrivate", "F14ClothingNeckPinNCRPrivate1st", "F14ClothingNeckPinNCRSpecialist",
            }));
        });
    }

    [Test]
    public async Task PicksSaveToTheDatabase()
    {
        var db = Pair.Server.ResolveDependency<IServerDbManager>();
        var user = Guid.NewGuid();
        await Pair.Server.WaitPost(() => { });

        List<FactionRankPick> rows = new();
        var task = Task.CompletedTask;
        await Pair.Server.WaitPost(() => task = SaveAndLoad());
        await PoolManager.WaitUntil(Pair.Server, () => task.IsCompleted);
        await task;

        Assert.That(rows.Select(r => (r.Slot, r.Pin)), Is.EquivalentTo(new[] { (0, "second"), (1, "other") }));
        return;

        async Task SaveAndLoad()
        {
            await db.SetFactionRankPickAsync(user, 0, "progression", "first");
            await db.SetFactionRankPickAsync(user, 0, "progression", "second");
            await db.SetFactionRankPickAsync(user, 1, "progression", "other");
            rows = await db.GetFactionRankPicksAsync(user);
        }
    }

    [Test]
    public async Task ClientIsToldItsRanks()
    {
        var client = Pair.Client;
        var slot = 0;
        await Pair.Server.WaitAssertion(() =>
        {
            var preferences = Pair.Server.ResolveDependency<IServerPreferencesManager>();
            Assert.That(preferences.TryGetCachedPreferences(Pair.Player!.UserId, out var prefs));
            slot = prefs!.SelectedCharacterIndex;
        });

        var picks = client.EntMan.System<Content.Client._WW.Roles.FactionRankPickSystem>();
        NCRRankPinProgressionPrototype progression = default!;
        await client.WaitAssertion(() =>
        {
            progression = picks.GetProgression(HeavyTrooperJob)!;
            Assert.That(progression, Is.Not.Null);
            picks.GetStanding(slot, progression);
        });
        await Pair.RunTicksSync(10);

        await client.WaitAssertion(() =>
        {
            var standing = picks.GetStanding(slot, progression);
            Assert.That(standing, Is.Not.Null, "the server didn't answer");
            Assert.That(standing!.Held, Is.Zero);
            Assert.That(standing.Highest, Is.Zero);

            // Asking for a locked rank changes nothing.
            picks.SetPick(slot, progression, progression.Thresholds[2].Entity);
        });
        await Pair.RunTicksSync(10);
        await client.WaitAssertion(() => Assert.That(picks.GetStanding(slot, progression)!.Held, Is.Zero));
    }
}
