using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Rabbithole.Domain.Database.Migrations;

/// <inheritdoc />
public partial class _20261208221907_AddListenHistory : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "ListenBrainzImportedAt",
            table: "Users",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Listens",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                ListenedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Source = table.Column<int>(type: "integer", nullable: false),
                Title = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                ArtistName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                AlbumName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                DurationSeconds = table.Column<int>(type: "integer", nullable: true),
                SongId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                AlbumId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                ArtistId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                RecordingMbid = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Listens", x => x.Id);
                table.ForeignKey(
                    name: "FK_Listens_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Listens_UserId_ListenedAt",
            table: "Listens",
            columns: new[] { "UserId", "ListenedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Listens");

        migrationBuilder.DropColumn(
            name: "ListenBrainzImportedAt",
            table: "Users");
    }
}
