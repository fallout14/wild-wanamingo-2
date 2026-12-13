// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_RMC14/Mortar/SetMortarDoAfterEvent.cs
// Changed for Wild Wanamingo: Target renamed to TargetTile, since DoAfterEvent now has its own Target.
using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._RMC14.Mortar;

[Serializable, NetSerializable]
public sealed partial class SetMortarDoAfterEvent : SimpleDoAfterEvent
{
    /// <summary>
    /// Grid offset the mortar is aimed at, before the dial adjustment.
    /// </summary>
    public readonly Vector2i TargetTile;

    /// <summary>
    /// Fine adjustment added to <see cref="TargetTile"/>.
    /// </summary>
    public readonly Vector2i Dial;

    public SetMortarDoAfterEvent(Vector2i target, Vector2i dial)
    {
        TargetTile = target;
        Dial = dial;
    }
}
