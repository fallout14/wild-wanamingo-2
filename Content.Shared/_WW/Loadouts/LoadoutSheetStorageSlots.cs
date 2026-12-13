namespace Content.Shared._WW.Loadouts;

/// <summary>
/// The loadout sheet's non-clothing tiles, as named by <c>LoadoutGroupPrototype.SheetSlot</c>. Clothing tiles use
/// inventory slot names.
/// </summary>
public static class LoadoutSheetStorageSlots
{
    /// <summary>Long guns and two-handed weapons.</summary>
    public const string Primary = "Primary";

    /// <summary>Pistols.</summary>
    public const string Sidearm = "Sidearm";

    /// <summary>One-handed melee weapons.</summary>
    public const string Melee = "Melee";

    /// <summary>The job's old issue-kit supplies.</summary>
    public const string Supplies = "Supplies";
}
