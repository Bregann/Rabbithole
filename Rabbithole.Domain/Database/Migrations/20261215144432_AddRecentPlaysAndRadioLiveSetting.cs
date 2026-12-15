using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Rabbithole.Domain.Database.Migrations;

/// <inheritdoc />
public partial class _20261215144432_AddRecentPlaysAndRadioLiveSetting : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PlaylistPlays");

        migrationBuilder.AddColumn<bool>(
            name: "RadioSkipsLiveSongs",
            table: "Users",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "RecentPlays",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                Kind = table.Column<int>(type: "integer", nullable: false),
                ItemId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                Name = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                Subtitle = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                Meta = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                CoverArtId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                PlayedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RecentPlays", x => x.Id);
                table.ForeignKey(
                    name: "FK_RecentPlays_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_RecentPlays_UserId_Kind_ItemId",
            table: "RecentPlays",
            columns: new[] { "UserId", "Kind", "ItemId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RecentPlays_UserId_PlayedAt",
            table: "RecentPlays",
            columns: new[] { "UserId", "PlayedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "RecentPlays");

        migrationBuilder.DropColumn(
            name: "RadioSkipsLiveSongs",
            table: "Users");

        migrationBuilder.CreateTable(
            name: "PlaylistPlays",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                PlayedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                PlaylistId = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PlaylistPlays", x => x.Id);
                table.ForeignKey(
                    name: "FK_PlaylistPlays_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PlaylistPlays_UserId_PlaylistId",
            table: "PlaylistPlays",
            columns: new[] { "UserId", "PlaylistId" },
            unique: true);
    }
}
