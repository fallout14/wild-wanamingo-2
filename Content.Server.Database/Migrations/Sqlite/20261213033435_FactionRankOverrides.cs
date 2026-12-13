using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Content.Server.Database.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class FactionRankOverrides : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "faction_rank_override",
                columns: table => new
                {
                    faction_rank_override_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    player_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    progression = table.Column<string>(type: "TEXT", nullable: false),
                    pin = table.Column<string>(type: "TEXT", nullable: false),
                    is_cap = table.Column<bool>(type: "INTEGER", nullable: false),
                    set_by = table.Column<string>(type: "TEXT", nullable: true),
                    set_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_faction_rank_override", x => x.faction_rank_override_id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_faction_rank_override_player_id_progression",
                table: "faction_rank_override",
                columns: new[] { "player_id", "progression" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "faction_rank_override");
        }
    }
}
