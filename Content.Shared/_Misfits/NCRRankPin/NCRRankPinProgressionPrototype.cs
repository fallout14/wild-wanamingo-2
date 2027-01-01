// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14): Content.Shared/_Misfits/NCRRankPin/NCRRankPinProgressionPrototype.cs

using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.Manager.Attributes;

namespace Content.Shared._Misfits.NCRRankPin;

/// <summary>
/// Defines rank pin progression for a group of NCR jobs.
/// NCRRankPinSpawnSystem reads these at round start and gives the appropriate pin
/// directly into the player's hand based on their accumulated playtime.
/// </summary>
[Prototype("ncrRankPinProgression")]
public sealed partial class NCRRankPinProgressionPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>Jobs this progression applies to.</summary>
    [DataField(required: true)]
    public List<ProtoId<JobPrototype>> Jobs = new();

    /// <summary>
    /// When <see cref="DepartmentTracker"/> is false: a playtime tracker ID (e.g. "F14NCRSquadLeader").
    /// When <see cref="DepartmentTracker"/> is true: a DepartmentPrototype ID (e.g. "F14NCR")
    /// whose member job times are summed together.
    /// </summary>
    [DataField(required: true)]
    public string Tracker = string.Empty;

    /// <summary>If true, sum all role tracker times in the department named by <see cref="Tracker"/>.</summary>
    [DataField]
    public bool DepartmentTracker;

    /// <summary>
    /// Thresholds in ascending order of <see cref="NCRRankPinThreshold.Min"/>.
    /// The system picks the highest threshold the player meets.
    /// </summary>
    [DataField(required: true)]
    public List<NCRRankPinThreshold> Thresholds = new();

    // WW Change start - ranks without pins, and earned ranks the client can work out too
    /// <summary>
    /// If true, the rank is stamped on the player's ID instead of handing over a pin, for factions that wear none.
    /// The threshold entities then only hold the rank's title and prefix.
    /// </summary>
    [DataField]
    public bool StampOnId;

    /// <summary>
    /// Index of the highest threshold these playtimes reach, or -1 for none.
    /// </summary>
    /// <param name="times">Time played per playtime tracker.</param>
    /// <param name="prototypes">Used to look up the department's jobs when <see cref="DepartmentTracker"/> is set.</param>
    public int GetEarned(IReadOnlyDictionary<string, TimeSpan> times, IPrototypeManager prototypes)
    {
        var totalSeconds = GetTrackerSeconds(times, prototypes);
        var earned = -1;
        for (var i = 0; i < Thresholds.Count; i++)
        {
            if (totalSeconds >= Thresholds[i].Min && (earned < 0 || Thresholds[i].Min >= Thresholds[earned].Min))
                earned = i;
        }

        return earned;
    }

    private int GetTrackerSeconds(IReadOnlyDictionary<string, TimeSpan> times, IPrototypeManager prototypes)
    {
        if (!DepartmentTracker)
            return times.TryGetValue(Tracker, out var time) ? (int) time.TotalSeconds : 0;

        if (!prototypes.TryIndex<DepartmentPrototype>(Tracker, out var department))
            return 0;

        var total = TimeSpan.Zero;
        foreach (var role in department.Roles)
        {
            // Resolve the job's actual playTimeTracker ID so renamed trackers are found correctly.
            var trackerId = prototypes.TryIndex(role, out var job) ? job.PlayTimeTracker.Id : role.Id;
            if (times.TryGetValue(trackerId, out var roleTime))
                total += roleTime;
        }

        return (int) total.TotalSeconds;
    }
    // WW Change end
}

[DataDefinition]
public sealed partial class NCRRankPinThreshold
{
    /// <summary>Minimum seconds required (0 = always available).</summary>
    [DataField]
    public int Min;

    /// <summary>Entity prototype to spawn as the rank pin.</summary>
    [DataField(required: true)]
    public EntProtoId Entity;
}
