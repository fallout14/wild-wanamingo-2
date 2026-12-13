// Rebuilt from fallout14-template's faction rank rows (https://github.com/fallout14/fallout14-template):
// Content.Server.Database/Model.cs (FactionCharacterRank). Here a row is per player and pin progression, not per
// character, and it only stores what leadership set; playtime still earns ranks on its own.
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Content.Server.Database;

/// <summary>
/// Model setup for faction rank overrides.
/// </summary>
internal static class ModelFactionRank
{
    /// <summary>
    /// Registers <see cref="FactionRankOverride"/>: one row per player and pin progression.
    /// </summary>
    public static void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FactionRankOverride>()
            .HasIndex(e => new { e.PlayerId, e.Progression })
            .IsUnique();
    }
}

/// <summary>
/// A rank that faction leadership set for a player through the faction roster. A grant is a floor (they wear at
/// least this pin even without the hours); a cap is a ceiling (a demotion, kept until leadership changes it).
/// </summary>
[Table("faction_rank_override")]
public sealed class FactionRankOverride
{
    /// <summary>Row ID.</summary>
    [Required, Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    /// <summary>The player the rank applies to.</summary>
    [Required]
    public Guid PlayerId { get; set; }

    /// <summary>The ncrRankPinProgression prototype the pin belongs to.</summary>
    [Required]
    public string Progression { get; set; } = null!;

    /// <summary>The pin entity prototype.</summary>
    [Required]
    public string Pin { get; set; } = null!;

    /// <summary>True for a demotion cap, false for a promotion floor.</summary>
    [Required]
    public bool IsCap { get; set; }

    /// <summary>Who set it, for the admin log.</summary>
    public string? SetBy { get; set; }

    /// <summary>When it was set.</summary>
    [Required]
    public DateTime SetAt { get; set; }
}
