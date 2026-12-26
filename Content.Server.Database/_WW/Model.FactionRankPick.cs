// Rebuilt from fallout14-template's faction rank rows (https://github.com/fallout14/fallout14-template):
// Content.Server.Database/Model.cs (FactionCharacterRank.HeldRank). Here a row is per character slot, so renaming a
// character keeps the pick.
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Content.Server.Database;

/// <summary>
/// Model setup for faction rank picks.
/// </summary>
internal static class ModelFactionRankPick
{
    /// <summary>
    /// Registers <see cref="FactionRankPick"/>: one row per player, character slot and pin progression.
    /// </summary>
    public static void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FactionRankPick>()
            .HasIndex(e => new { e.PlayerId, e.Slot, e.Progression })
            .IsUnique();
    }
}

/// <summary>
/// The rank pin a player chose to wear on one character, out of those they have unlocked.
/// </summary>
[Table("faction_rank_pick")]
public sealed class FactionRankPick
{
    /// <summary>Row ID.</summary>
    [Required, Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    /// <summary>The player who picked it.</summary>
    [Required]
    public Guid PlayerId { get; set; }

    /// <summary>The character slot it applies to.</summary>
    [Required]
    public int Slot { get; set; }

    /// <summary>The ncrRankPinProgression prototype the pin belongs to.</summary>
    [Required]
    public string Progression { get; set; } = null!;

    /// <summary>The pin entity prototype.</summary>
    [Required]
    public string Pin { get; set; } = null!;
}
