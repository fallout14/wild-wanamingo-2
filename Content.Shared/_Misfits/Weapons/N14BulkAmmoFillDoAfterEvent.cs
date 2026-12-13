// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Weapons/N14AmmoBackpackSystem.cs
using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Weapons;

/// <summary>
/// One-shot do-after for dumping a linked belt's entire contents into an ammo backpack.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class N14BulkAmmoFillDoAfterEvent : SimpleDoAfterEvent
{
}
