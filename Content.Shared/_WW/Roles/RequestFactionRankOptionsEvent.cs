// WW: rank picker, rebuilt from fallout14-template (https://github.com/fallout14/fallout14-template):
// Content.Shared/_Misfits/FactionRank/FactionRankPreferenceMessages.cs.
using Robust.Shared.Serialization;

namespace Content.Shared._WW.Roles;

/// <summary>
/// Client to server: which ranks may this character wear?
/// </summary>
[Serializable, NetSerializable]
public sealed class RequestFactionRankOptionsEvent(int slot) : EntityEventArgs
{
    /// <summary>The character slot asked about.</summary>
    public readonly int Slot = slot;
}
