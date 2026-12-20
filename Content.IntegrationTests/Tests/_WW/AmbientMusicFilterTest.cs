#nullable enable
using System.Linq;
using Content.Client._WW.Audio;
using Content.IntegrationTests.Fixtures;
using Content.Shared._WW.Audio;
using Content.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WW;

/// <summary>
/// Only Fallout ambience plays: Wizden's ambient music is muted without silencing the Fallout tracks, and the
/// looping area ambience always has one clear winner.
/// </summary>
[TestOf(typeof(AmbientMusicFilterSystem))]
public sealed class AmbientMusicFilterTest : GameTest
{
    /// <summary>
    /// The filter cancels the roll whenever a Wizden track wins, so every Fallout track must outrank every Wizden
    /// one. Otherwise Wizden's morgue or chapel music would mute the Fallout indoor ambience.
    /// </summary>
    [Test]
    public async Task FalloutMusicOutranksWizdenMusic()
    {
        var protoMan = Pair.Client.ProtoMan;

        await Pair.Client.WaitAssertion(() =>
        {
            var music = protoMan.EnumeratePrototypes<AmbientMusicPrototype>().ToList();
            var fallout = music.Where(m => AmbientMusicFilterSystem.IsAllowed(m.ID)).ToList();
            var wizden = music.Where(m => !AmbientMusicFilterSystem.IsAllowed(m.ID)).ToList();

            Assert.That(fallout, Is.Not.Empty, "No Fallout ambient music is loaded.");

            if (wizden.Count == 0)
                return;

            var highestWizden = wizden.MaxBy(m => m.Priority)!;
            Assert.Multiple(() =>
            {
                foreach (var track in fallout)
                {
                    Assert.That(track.Priority, Is.GreaterThan(highestWizden.Priority),
                        $"Fallout ambientMusic {track.ID} (priority {track.Priority}) does not outrank Wizden's "
                        + $"{highestWizden.ID} (priority {highestWizden.Priority}).");
                }
            });
        });
    }

    /// <summary>
    /// Only IDs with the Fallout prefix are allowed to play.
    /// </summary>
    [TestCase("F14Wasteland", ExpectedResult = true)]
    [TestCase("General", ExpectedResult = false)]
    [TestCase("Morgue", ExpectedResult = false)]
    public bool OnlyFalloutIdsAreAllowed(string ambientMusicId)
    {
        return AmbientMusicFilterSystem.IsAllowed(ambientMusicId);
    }

    /// <summary>
    /// Two area ambiences on one priority would make the loop depend on load order.
    /// </summary>
    [Test]
    public async Task AreaAmbiencePrioritiesAreUnique()
    {
        var protoMan = Pair.Client.ProtoMan;

        await Pair.Client.WaitAssertion(() =>
        {
            var areas = protoMan.EnumeratePrototypes<AreaAmbiencePrototype>().ToList();
            Assert.That(areas, Is.Not.Empty, "No area ambience is loaded.");

            var clashes = areas
                .GroupBy(a => a.Priority)
                .Where(g => g.Count() > 1)
                .Select(g => $"{g.Key}: {string.Join(", ", g.Select(a => a.ID))}")
                .ToList();

            Assert.That(clashes, Is.Empty, $"Area ambiences share a priority: {string.Join("; ", clashes)}");
        });
    }
}
