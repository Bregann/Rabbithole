using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Rabbithole.Domain.Database.Migrations;

/// <inheritdoc />
public partial class _20261208222204_AddAudiobooks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Audiobooks",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                FolderPath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                Author = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Narrator = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Description = table.Column<string>(type: "text", nullable: true),
                Year = table.Column<int>(type: "integer", nullable: true),
                DurationSeconds = table.Column<int>(type: "integer", nullable: false),
                Signature = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                AddedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ScannedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Audiobooks", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AudiobookChapters",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AudiobookId = table.Column<int>(type: "integer", nullable: false),
                Index = table.Column<int>(type: "integer", nullable: false),
                Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                FileIndex = table.Column<int>(type: "integer", nullable: false),
                StartSeconds = table.Column<double>(type: "double precision", nullable: false),
                DurationSeconds = table.Column<double>(type: "double precision", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AudiobookChapters", x => x.Id);
                table.ForeignKey(
                    name: "FK_AudiobookChapters_Audiobooks_AudiobookId",
                    column: x => x.AudiobookId,
                    principalTable: "Audiobooks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AudiobookCovers",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AudiobookId = table.Column<int>(type: "integer", nullable: false),
                Size = table.Column<int>(type: "integer", nullable: false),
                Data = table.Column<byte[]>(type: "bytea", nullable: false),
                ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AudiobookCovers", x => x.Id);
                table.ForeignKey(
                    name: "FK_AudiobookCovers_Audiobooks_AudiobookId",
                    column: x => x.AudiobookId,
                    principalTable: "Audiobooks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AudiobookFiles",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AudiobookId = table.Column<int>(type: "integer", nullable: false),
                Index = table.Column<int>(type: "integer", nullable: false),
                RelativePath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                DurationSeconds = table.Column<int>(type: "integer", nullable: false),
                ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                SizeBytes = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AudiobookFiles", x => x.Id);
                table.ForeignKey(
                    name: "FK_AudiobookFiles_Audiobooks_AudiobookId",
                    column: x => x.AudiobookId,
                    principalTable: "Audiobooks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AudiobookProgress",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                AudiobookId = table.Column<int>(type: "integer", nullable: false),
                FileIndex = table.Column<int>(type: "integer", nullable: false),
                PositionSeconds = table.Column<int>(type: "integer", nullable: false),
                IsFinished = table.Column<bool>(type: "boolean", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AudiobookProgress", x => x.Id);
                table.ForeignKey(
                    name: "FK_AudiobookProgress_Audiobooks_AudiobookId",
                    column: x => x.AudiobookId,
                    principalTable: "Audiobooks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AudiobookProgress_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AudiobookChapters_AudiobookId_Index",
            table: "AudiobookChapters",
            columns: new[] { "AudiobookId", "Index" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AudiobookCovers_AudiobookId_Size",
            table: "AudiobookCovers",
            columns: new[] { "AudiobookId", "Size" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AudiobookFiles_AudiobookId_Index",
            table: "AudiobookFiles",
            columns: new[] { "AudiobookId", "Index" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AudiobookProgress_AudiobookId",
            table: "AudiobookProgress",
            column: "AudiobookId");

        migrationBuilder.CreateIndex(
            name: "IX_AudiobookProgress_UserId_AudiobookId",
            table: "AudiobookProgress",
            columns: new[] { "UserId", "AudiobookId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AudiobookProgress_UserId_UpdatedAt",
            table: "AudiobookProgress",
            columns: new[] { "UserId", "UpdatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Audiobooks_FolderPath",
            table: "Audiobooks",
            column: "FolderPath",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AudiobookChapters");

        migrationBuilder.DropTable(
            name: "AudiobookCovers");

        migrationBuilder.DropTable(
            name: "AudiobookFiles");

        migrationBuilder.DropTable(
            name: "AudiobookProgress");

        migrationBuilder.DropTable(
            name: "Audiobooks");
    }
}
