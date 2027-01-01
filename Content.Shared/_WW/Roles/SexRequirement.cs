// WW: a job requirement on the character's sex, for the Legion.
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Shared.Humanoid;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using JetBrains.Annotations;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._WW.Roles;

/// <summary>
/// Requires the character's sex to be one of those listed, or none of them when inverted.
/// </summary>
[UsedImplicitly]
[Serializable, NetSerializable]
public sealed partial class SexRequirement : JobRequirement
{
    /// <summary>
    /// The sexes that may take the role.
    /// </summary>
    [DataField(required: true)]
    public HashSet<Sex> Sexes = new();

    /// <inheritdoc/>
    public override bool Check(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HumanoidCharacterProfile? profile,
        IReadOnlyDictionary<string, TimeSpan> playTimes,
        [NotNullWhen(false)] out FormattedMessage? reason)
    {
        reason = null;

        // Ghosts taking a ghost role have no profile, and nothing to check.
        if (profile is null || Sexes.Contains(profile.Sex) != Inverted)
            return true;

        var allowed = Enum.GetValues<Sex>().Where(s => Sexes.Contains(s) != Inverted).Select(SexName);
        reason = FormattedMessage.FromMarkupPermissive(
            Loc.GetString("role-sex-requirement", ("sexes", string.Join(", ", allowed))));
        return false;
    }

    private static string SexName(Sex sex)
    {
        return Loc.GetString(sex switch
        {
            Sex.Male => "humanoid-profile-editor-sex-male-text",
            Sex.Female => "humanoid-profile-editor-sex-female-text",
            _ => "humanoid-profile-editor-sex-unsexed-text",
        });
    }
}
