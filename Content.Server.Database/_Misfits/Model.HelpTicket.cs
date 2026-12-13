// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server.Database/Model.cs
// Changed for Wild Wanamingo: lives in its own file and registers itself through ModelHelpTicket.OnModelCreating, so
// Model.cs only gains one line. The template's help_ticket_message table is left out; its feature was disabled there.
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Content.Server.Database;

/// <summary>
/// Model setup for the help ticket audit log.
/// </summary>
internal static class ModelHelpTicket
{
    /// <summary>
    /// Registers <see cref="HelpTicketEvent"/> and indexes it by player and time for audit queries.
    /// </summary>
    public static void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<HelpTicketEvent>()
            .HasIndex(e => e.PlayerId);

        modelBuilder.Entity<HelpTicketEvent>()
            .HasIndex(e => e.OccurredAt);
    }
}

/// <summary>
/// Append-only audit log of every help ticket lifecycle event (created, claimed, unclaimed, resolved, reopened,
/// auto-resolved). Survives round restarts so staff handling can be reviewed across rounds.
/// </summary>
[Table("help_ticket_event")]
public sealed class HelpTicketEvent
{
    /// <summary>Row ID.</summary>
    [Required, Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    /// <summary>The player who owns the ticket.</summary>
    [Required]
    public Guid PlayerId { get; set; }

    /// <summary>Player name captured at the time of the event.</summary>
    [Required]
    public string PlayerName { get; set; } = null!;

    /// <summary>In-round sequential ticket number.</summary>
    [Required]
    public int TicketId { get; set; }

    /// <summary>HelpTicketType stored as int (AdminHelp=0, MentorHelp=1).</summary>
    [Required]
    public int TicketType { get; set; }

    /// <summary>HelpTicketEventType stored as int (Created=0, Claimed=1, ...).</summary>
    [Required]
    public int EventType { get; set; }

    /// <summary>Name of the admin or mentor involved; null for player-created and auto-resolved events.</summary>
    public string? AdminName { get; set; }

    /// <summary>ID of the admin or mentor; null when no staff member is involved.</summary>
    public Guid? AdminId { get; set; }

    /// <summary>UTC time the event happened.</summary>
    [Required]
    public DateTime OccurredAt { get; set; }
}
