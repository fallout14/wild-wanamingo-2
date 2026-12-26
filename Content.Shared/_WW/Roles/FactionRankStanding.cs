// WW: rank picker, rebuilt from fallout14-template (https://github.com/fallout14/fallout14-template):
// Content.Shared/_Misfits/FactionRank/FactionRankPreferenceMessages.cs.
using Robust.Shared.Serialization;

namespace Content.Shared._WW.Roles;

/// <summary>
/// Where a character stands on one pin progression. The numbers index its thresholds; -1 is no rank yet.
/// </summary>
/// <param name="Progression">The ncrRankPinProgression prototype.</param>
/// <param name="Earned">The highest rank their playtime reaches.</param>
/// <param name="Highest">The highest rank they may wear, after leadership's promotions and demotions.</param>
/// <param name="Held">The rank they will wear.</param>
[Serializable, NetSerializable]
public sealed record FactionRankStanding(string Progression, int Earned, int Highest, int Held);
