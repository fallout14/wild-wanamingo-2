// Rebuilt from fallout14-template's faction loadout kits (https://github.com/fallout14/fallout14-template):
// Content.Shared/_Misfits/LoadoutKit/LoadoutKitPrototype.cs (jobTiers). Here only the job levels; the gear lists
// themselves are Wizden loadout groups.
using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Shared._WW.Loadouts;

/// <summary>
/// A faction's job levels for the loadout sheet. Gear marked with a level is offered to every job in the faction
/// but only jobs at that level or above may take it, so senior ranks can pick anything the ranks below them wear.
/// </summary>
[Prototype]
public sealed partial class GearLadderPrototype : IPrototype
{
    /// <inheritdoc/>
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Each job's level, 1 being the lowest.
    /// </summary>
    [DataField(required: true)]
    public Dictionary<ProtoId<JobPrototype>, int> Jobs = new();
}
