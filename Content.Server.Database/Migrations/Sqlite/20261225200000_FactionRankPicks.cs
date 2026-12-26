using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Content.Server.Database.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class FactionRankPicks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "faction_rank_pick",
                columns: table => new
                {
                    faction_rank_pick_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    player_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    slot = table.Column<int>(type: "INTEGER", nullable: false),
                    progression = table.Column<string>(type: "TEXT", nullable: false),
                    pin = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_faction_rank_pick", x => x.faction_rank_pick_id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_faction_rank_pick_player_id_slot_progression",
                table: "faction_rank_pick",
                columns: new[] { "player_id", "slot", "progression" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "faction_rank_pick");
        }
    }
}
