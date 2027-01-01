// WW: loadout gear that unlocks with a faction rank, like the Decanus helmets and tunics.
using System.Diagnostics.CodeAnalysis;
using Content.Shared._Misfits.NCRRankPin;
using Content.Shared._Misfits.RankTitle;
using Content.Shared.Players.PlayTimeTracking;
using Content.Shared.Preferences;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Preferences.Loadouts.Effects;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._WW.Loadouts;

/// <summary>
/// Gear that opens once a player's playtime has unlocked a rank. It stays open whichever unlocked rank they pick to
/// wear. Ranks set by leadership aren't known to the client, so they don't count here.
/// </summary>
public sealed partial class RankUnlockLoadoutEffect : LoadoutEffect
{
    /// <summary>
    /// The ranks the job climbs.
    /// </summary>
    [DataField(required: true)]
    public ProtoId<NCRRankPinProgressionPrototype> Progression;

    /// <summary>
    /// The rank that unlocks the gear: one of the progression's threshold entities.
    /// </summary>
    [DataField(required: true)]
    public EntProtoId Rank;

    /// <inheritdoc/>
    public override bool Validate(
        HumanoidCharacterProfile profile,
        RoleLoadout loadout,
        ICommonSession? session,
        IDependencyCollection collection,
        [NotNullWhen(false)] out FormattedMessage? reason)
    {
        reason = null;

        // No player to check, as in Wizden's JobRequirementLoadoutEffect.
        if (session == null)
            return true;

        var prototypes = collection.Resolve<IPrototypeManager>();
        var progression = prototypes.Index(Progression);
        var needed = progression.Thresholds.FindIndex(t => t.Entity == Rank);
        var times = collection.Resolve<ISharedPlaytimeManager>().GetPlayTimes(session);
        if (needed >= 0 && progression.GetEarned(times, prototypes) >= needed)
            return true;

        var hours = needed >= 0 ? progression.Thresholds[needed].Min / 3600 : 0;
        var name = prototypes.Index(Rank)
            .TryGetComponent<RankTitleComponent>(out var title, collection.Resolve<IComponentFactory>())
                ? title.RankTitle
                : Rank.Id;
        reason = FormattedMessage.FromMarkupOrThrow(
            Loc.GetString("loadout-gear-rank-unlock", ("rank", name), ("hours", hours)));
        return false;
    }
}
