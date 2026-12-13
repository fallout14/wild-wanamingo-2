// Rebuilt from fallout14-template's FactionRoster (https://github.com/fallout14/fallout14-template):
// Content.Shared/_Misfits/FactionRoster/FactionRosterPrototype.cs. One rank ladder, no oath or recruit offer.
using Content.Shared._Misfits.NCRRankPin;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Shared._WW.Roles;

/// <summary>
/// A faction's roster: lets its leadership see who is in the faction and hand out or take back the whitelisted
/// jobs below their own, and lets rank managers move a member's rank pin. Membership is the job whitelist, so every
/// change is the same database write as the admin whitelist panel.
/// </summary>
[Prototype]
public sealed partial class FactionRosterPrototype : IPrototype
{
    /// <inheritdoc/>
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// The roster window's title.
    /// </summary>
    [DataField(required: true)]
    public LocId Name;

    /// <summary>
    /// Players on duty in this department's jobs are listed even without a whitelist.
    /// </summary>
    [DataField(required: true)]
    public ProtoId<DepartmentPrototype> Department;

    /// <summary>
    /// Whitelisted jobs leadership hands out, lowest first. Someone on a rank may manage the ranks below it.
    /// </summary>
    [DataField]
    public List<ProtoId<JobPrototype>> Ranks = new();

    /// <summary>
    /// Jobs above every rank: they may manage all of them.
    /// </summary>
    [DataField]
    public List<ProtoId<JobPrototype>> Command = new();

    /// <summary>
    /// Jobs that may promote or demote a member's rank pin (see <see cref="NCRRankPinProgressionPrototype"/>).
    /// </summary>
    [DataField]
    public List<ProtoId<JobPrototype>> PinManagers = new();

    /// <summary>
    /// How close, in tiles, a player must stand to be recruited onto the lowest rank.
    /// </summary>
    [DataField]
    public float RecruitRange = 3f;
}
