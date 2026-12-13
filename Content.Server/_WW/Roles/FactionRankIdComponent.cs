namespace Content.Server._WW.Roles;

/// <summary>
/// A job rank stamped on an ID at spawn (see <see cref="Content.Shared._WW.Roles.FactionJobRanksPrototype"/>).
/// </summary>
[RegisterComponent, Access(typeof(FactionRankSystem))]
public sealed partial class FactionRankIdComponent : Component
{
    /// <summary>
    /// The rank's name.
    /// </summary>
    [DataField]
    public string Name = string.Empty;

    /// <summary>
    /// Short form put in front of the carrier's name in chat and radio.
    /// </summary>
    [DataField]
    public string Prefix = string.Empty;
}
