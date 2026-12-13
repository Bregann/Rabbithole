using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Rabbithole.Domain.Database.Migrations;

/// <inheritdoc />
public partial class _20261207221412_AddMusicRequests : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "MusicRequests",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                Kind = table.Column<int>(type: "integer", nullable: false),
                ArtistName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                AlbumTitle = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                ForeignArtistId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                ForeignAlbumId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                LidarrArtistId = table.Column<int>(type: "integer", nullable: false),
                LidarrAlbumId = table.Column<int>(type: "integer", nullable: true),
                CoverUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                RequestedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MusicRequests", x => x.Id);
                table.ForeignKey(
                    name: "FK_MusicRequests_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MusicRequests_ForeignAlbumId",
            table: "MusicRequests",
            column: "ForeignAlbumId");

        migrationBuilder.CreateIndex(
            name: "IX_MusicRequests_ForeignArtistId",
            table: "MusicRequests",
            column: "ForeignArtistId");

        migrationBuilder.CreateIndex(
            name: "IX_MusicRequests_UserId_RequestedAt",
            table: "MusicRequests",
            columns: new[] { "UserId", "RequestedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MusicRequests");
    }
}
