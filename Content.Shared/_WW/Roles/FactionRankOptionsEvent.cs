// WW: rank picker, rebuilt from fallout14-template (https://github.com/fallout14/fallout14-template):
// Content.Shared/_Misfits/FactionRank/FactionRankPreferenceMessages.cs.
using Robust.Shared.Serialization;

namespace Content.Shared._WW.Roles;

/// <summary>
/// Server to client: where a character stands on every pin progression.
/// </summary>
[Serializable, NetSerializable]
public sealed class FactionRankOptionsEvent(int slot, List<FactionRankStanding> standings) : EntityEventArgs
{
    /// <summary>The character slot.</summary>
    public readonly int Slot = slot;

    /// <summary>One entry per pin progression.</summary>
    public readonly List<FactionRankStanding> Standings = standings;
}
