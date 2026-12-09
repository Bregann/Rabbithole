using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Rabbithole.Domain.Database.Migrations;

/// <inheritdoc />
public partial class _20261209204515_AddAudiobookUploads : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AudiobookUploads",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<int>(type: "integer", nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Author = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                FolderPath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AudiobookUploads", x => x.Id);
                table.ForeignKey(
                    name: "FK_AudiobookUploads_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AudiobookUploadFiles",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AudiobookUploadId = table.Column<Guid>(type: "uuid", nullable: false),
                Index = table.Column<int>(type: "integer", nullable: false),
                FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                ReceivedBytes = table.Column<long>(type: "bigint", nullable: false),
                IsCover = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AudiobookUploadFiles", x => x.Id);
                table.ForeignKey(
                    name: "FK_AudiobookUploadFiles_AudiobookUploads_AudiobookUploadId",
                    column: x => x.AudiobookUploadId,
                    principalTable: "AudiobookUploads",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AudiobookUploadFiles_AudiobookUploadId_Index",
            table: "AudiobookUploadFiles",
            columns: new[] { "AudiobookUploadId", "Index" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AudiobookUploads_CompletedAt_UpdatedAt",
            table: "AudiobookUploads",
            columns: new[] { "CompletedAt", "UpdatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_AudiobookUploads_UserId_CompletedAt",
            table: "AudiobookUploads",
            columns: new[] { "UserId", "CompletedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AudiobookUploadFiles");

        migrationBuilder.DropTable(
            name: "AudiobookUploads");
    }
}
