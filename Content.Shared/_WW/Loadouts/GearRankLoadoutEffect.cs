// Rebuilt from fallout14-template's faction loadout kits (https://github.com/fallout14/fallout14-template):
// Content.Shared/_Misfits/LoadoutKit/LoadoutKitPrototype.cs (entry tier and jobs).
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Shared._WW.Players;
using Content.Shared.Preferences;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Preferences.Loadouts.Effects;
using Content.Shared.Roles;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._WW.Loadouts;

/// <summary>
/// Faction gear on the loadout sheet: only jobs at <see cref="Tier"/> or above on the faction's
/// <see cref="GearLadderPrototype"/> may take it, and, when <see cref="Jobs"/> is set, only those jobs. Gear a job
/// can't take yet still shows, locked, with the rank it needs.
/// </summary>
public sealed partial class GearRankLoadoutEffect : LoadoutEffect
{
    /// <summary>
    /// The faction's job levels.
    /// </summary>
    [DataField(required: true)]
    public ProtoId<GearLadderPrototype> Ladder;

    /// <summary>
    /// The lowest level that may take it.
    /// </summary>
    [DataField]
    public int Tier = 1;

    /// <summary>
    /// If set, only these jobs may take it (kit gear tied to one job, like the heavy trooper's power armour).
    /// </summary>
    [DataField]
    public List<ProtoId<JobPrototype>> Jobs = new();

    /// <summary>
    /// If set, the ladder's other jobs may also take it, whatever their level, when the player is whitelisted for
    /// this job (a Ranger in Veteran Ranger armor).
    /// </summary>
    [DataField]
    public ProtoId<JobPrototype>? OrWhitelistedFor;

    /// <inheritdoc/>
    public override bool Validate(
        HumanoidCharacterProfile profile,
        RoleLoadout loadout,
        ICommonSession? session,
        IDependencyCollection collection,
        [NotNullWhen(false)] out FormattedMessage? reason)
    {
        var protoMan = collection.Resolve<IPrototypeManager>();
        reason = null;
        var job = JobOf(loadout);
        protoMan.TryIndex(Ladder, out var ladder);

        if (OrWhitelistedFor is { } other && job is { } own && ladder != null && ladder.Jobs.ContainsKey(own)
            && job != other)
        {
            // No player to check, as in Wizden's JobRequirementLoadoutEffect.
            if (session == null || collection.Resolve<ISharedJobWhitelistManager>().IsAllowed(session, other))
                return true;

            var name = protoMan.TryIndex(other, out var whitelisted) ? whitelisted.LocalizedName : other.Id;
            reason = FormattedMessage.FromMarkupOrThrow(Loc.GetString("loadout-gear-whitelist", ("job", name)));
            return false;
        }

        if (Jobs.Count > 0 && (job == null || !Jobs.Contains(job.Value)))
        {
            var names = Jobs.Select(j => protoMan.TryIndex(j, out var p) ? p.LocalizedName : j.Id);
            reason = FormattedMessage.FromMarkupOrThrow(
                Loc.GetString("loadout-gear-job-only", ("jobs", string.Join(", ", names))));
            return false;
        }

        if (ladder == null)
            return true;

        var level = job is { } j2 ? ladder.Jobs.GetValueOrDefault(j2) : 0;
        if (level >= Tier)
            return true;

        var ranks = ladder.Jobs.Where(kv => kv.Value == Tier)
            .Select(kv => protoMan.TryIndex(kv.Key, out var p) ? p.LocalizedName : kv.Key.Id);
        reason = FormattedMessage.FromMarkupOrThrow(
            Loc.GetString("loadout-gear-rank", ("ranks", string.Join(", ", ranks))));
        return false;
    }

    /// <summary>
    /// The job a role loadout belongs to (role loadouts are named "Job" + the job's ID).
    /// </summary>
    public static ProtoId<JobPrototype>? JobOf(RoleLoadout loadout)
    {
        const string prefix = "Job";
        var role = loadout.Role.Id;
        return role.StartsWith(prefix) ? new ProtoId<JobPrototype>(role[prefix.Length..]) : (ProtoId<JobPrototype>?) null;
    }
}
