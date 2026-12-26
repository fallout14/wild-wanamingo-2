// WW: rank picker, rebuilt from fallout14-template (https://github.com/fallout14/fallout14-template):
// Content.Shared/_Misfits/FactionRank/FactionRankPreferenceMessages.cs.
using Robust.Shared.Serialization;

namespace Content.Shared._WW.Roles;

/// <summary>
/// Client to server: wear this rank on this character from the next spawn. The server checks it is unlocked.
/// </summary>
[Serializable, NetSerializable]
public sealed class SetFactionRankPickEvent(int slot, string progression, string pin) : EntityEventArgs
{
    /// <summary>The character slot the pick is for.</summary>
    public readonly int Slot = slot;

    /// <summary>The ncrRankPinProgression prototype the pin belongs to.</summary>
    public readonly string Progression = progression;

    /// <summary>The picked pin's entity prototype.</summary>
    public readonly string Pin = pin;
}
