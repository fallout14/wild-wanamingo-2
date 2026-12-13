namespace Content.Shared._WW.Roles;

/// <summary>
/// The rank a job holds in a faction without rank pins.
/// </summary>
[DataDefinition]
public sealed partial class FactionJobRank
{
    /// <summary>
    /// The rank's name.
    /// </summary>
    [DataField(required: true)]
    public string Name = string.Empty;

    /// <summary>
    /// Short form put in front of the name in chat and radio.
    /// </summary>
    [DataField(required: true)]
    public string Prefix = string.Empty;
}
