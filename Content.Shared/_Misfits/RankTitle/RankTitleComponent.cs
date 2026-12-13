// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14): Content.Shared/_Misfits/RankTitle/RankTitleComponent.cs

namespace Content.Shared._Misfits.RankTitle;

/// <summary>
/// When equipped by a humanoid, overrides the job title shown in examine text with this rank display string.
/// </summary>
[RegisterComponent]
public sealed partial class RankTitleComponent : Component
{
    [DataField(required: true)]
    public string RankTitle = string.Empty;

    // WW Change start - faction ranks (fallout14-template's FactionRank, rebuilt in _WW/Roles)
    /// <summary>
    /// Short form put in front of the wearer's name in chat and radio, like "SGT".
    /// </summary>
    [DataField]
    public string? Prefix;

    /// <summary>
    /// How many living players may wear this pin at once in a round; 0 for no limit. A player who would earn a full
    /// rank gets the highest open one below it.
    /// </summary>
    [DataField]
    public int Max;
    // WW Change end
}
