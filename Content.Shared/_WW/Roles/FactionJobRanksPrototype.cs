// Rebuilt from fallout14-template's job rank blocks (https://github.com/fallout14/fallout14-template):
// Content.Shared/_Misfits/FactionRank/FactionRankComponent.cs (JobRank). Kept out of Wizden's JobPrototype.
using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Shared._WW.Roles;

/// <summary>
/// Ranks for a faction whose ranks come from the job rather than a pin (Rangers, Legion, Brotherhood). The rank is
/// stamped on the player's ID at spawn, and whoever carries that ID gets the prefix.
/// </summary>
[Prototype]
public sealed partial class FactionJobRanksPrototype : IPrototype
{
    /// <inheritdoc/>
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Each job's rank.
    /// </summary>
    [DataField(required: true)]
    public Dictionary<ProtoId<JobPrototype>, FactionJobRank> Ranks = new();
}
