// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Weapons/N14AmmoBackpackSystem.cs

namespace Content.Shared._Misfits.Weapons;

/// <summary>
/// Marker for the belt-fed ammunition backpack that carries and feeds a super-heavy weapon.
/// </summary>
[RegisterComponent]
public sealed partial class N14AmmoBackpackComponent : Component
{
    /// <summary>
    ///     Loc string shown when the wearer tries to load their own pack.
    /// </summary>
    [DataField]
    public LocId CannotSelfLoadPopup = "ammo-backpack-cannot-self-load";

    /// <summary>
    ///     ItemSlot that holds the fed weapon in its cradle. Defaults to the shared "gun_holder" convention.
    /// </summary>
    [DataField]
    public string CradleSlot = "gun_holder";
}
