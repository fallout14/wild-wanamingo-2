// Rebuilt from fallout14-template's JobTier (https://github.com/fallout14/fallout14-template):
// Content.Shared/_Misfits/JobTier/JobTierPrototype.cs. Here a tier lists its own jobs, so Wizden's JobPrototype is
// left alone.
using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Shared._WW.Roles;

/// <summary>
/// Groups some of a department's jobs under one collapsible row in the lobby and late-join job lists, like NCR
/// Command or Legion Auxilia. Looks only: every job keeps its own slots, playtime, bans and gear.
/// </summary>
[Prototype]
public sealed partial class JobTierPrototype : IPrototype
{
    /// <inheritdoc/>
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// The row's title.
    /// </summary>
    [DataField(required: true)]
    public LocId Name;

    /// <summary>
    /// The jobs in the row. The row's icon is the first job's.
    /// </summary>
    [DataField(required: true)]
    public List<ProtoId<JobPrototype>> Jobs = new();

    /// <summary>
    /// The tier a job is in, if any.
    /// </summary>
    public static JobTierPrototype? ForJob(IPrototypeManager prototypes, ProtoId<JobPrototype> job)
    {
        foreach (var tier in prototypes.EnumeratePrototypes<JobTierPrototype>())
        {
            if (tier.Jobs.Contains(job))
                return tier;
        }

        return null;
    }
}
