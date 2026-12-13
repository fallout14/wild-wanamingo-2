using Content.Shared._WW.Roles;
using Robust.Shared.Prototypes;

namespace Content.Server._WW.Roles;

/// <summary>
/// Gives a faction leader the action that opens their faction's roster. Added by their job's special.
/// </summary>
[RegisterComponent, Access(typeof(FactionRosterSystem))]
public sealed partial class FactionRosterComponent : Component
{
    /// <summary>
    /// The roster the action opens.
    /// </summary>
    [DataField(required: true)]
    public ProtoId<FactionRosterPrototype> Roster;

    /// <summary>
    /// The action entity.
    /// </summary>
    [DataField]
    public EntityUid? Action;
}
