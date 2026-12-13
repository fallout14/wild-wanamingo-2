namespace Content.Shared._WW.Loadouts;

/// <summary>
/// Storage keys a loadout uses for loadout sheet items that aren't worn. They name no inventory slot, so Wizden's
/// loadout equip skips them; <c>LoadoutSheetDeliverySystem</c> places them once the job's gear is on.
/// </summary>
public static class LoadoutSheetStorage
{
    /// <summary>A long gun or two-handed weapon: suit storage, then the back, then the hands, then the bag.</summary>
    public const string Primary = "WWPrimary";

    /// <summary>A pistol or one-handed weapon: the belt, then a pocket, then the bag, then the hands.</summary>
    public const string Sidearm = "WWSidearm";

    /// <summary>Ammo and supplies: the belt (a quiver takes spears, a medical belt medicine), then the bag.</summary>
    public const string Bag = "WWBag";
}
