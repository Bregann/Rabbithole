using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Rabbithole.Domain.Database.Migrations;

/// <inheritdoc />
public partial class _20261208222114_AddPodcasts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PodcastFeeds",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                FeedUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                Author = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Description = table.Column<string>(type: "text", nullable: true),
                WebsiteUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                ImageUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastRefreshedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PodcastFeeds", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "PodcastEpisodes",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                PodcastFeedId = table.Column<int>(type: "integer", nullable: false),
                Guid = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                Title = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                PublishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                DurationSeconds = table.Column<int>(type: "integer", nullable: false),
                AudioUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PodcastEpisodes", x => x.Id);
                table.ForeignKey(
                    name: "FK_PodcastEpisodes_PodcastFeeds_PodcastFeedId",
                    column: x => x.PodcastFeedId,
                    principalTable: "PodcastFeeds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PodcastFeedImages",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                PodcastFeedId = table.Column<int>(type: "integer", nullable: false),
                Size = table.Column<int>(type: "integer", nullable: false),
                Data = table.Column<byte[]>(type: "bytea", nullable: false),
                ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PodcastFeedImages", x => x.Id);
                table.ForeignKey(
                    name: "FK_PodcastFeedImages_PodcastFeeds_PodcastFeedId",
                    column: x => x.PodcastFeedId,
                    principalTable: "PodcastFeeds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PodcastSubscriptions",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                PodcastFeedId = table.Column<int>(type: "integer", nullable: false),
                SubscribedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PodcastSubscriptions", x => x.Id);
                table.ForeignKey(
                    name: "FK_PodcastSubscriptions_PodcastFeeds_PodcastFeedId",
                    column: x => x.PodcastFeedId,
                    principalTable: "PodcastFeeds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_PodcastSubscriptions_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PodcastEpisodeProgress",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                PodcastEpisodeId = table.Column<int>(type: "integer", nullable: false),
                PositionSeconds = table.Column<int>(type: "integer", nullable: false),
                IsPlayed = table.Column<bool>(type: "boolean", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PodcastEpisodeProgress", x => x.Id);
                table.ForeignKey(
                    name: "FK_PodcastEpisodeProgress_PodcastEpisodes_PodcastEpisodeId",
                    column: x => x.PodcastEpisodeId,
                    principalTable: "PodcastEpisodes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_PodcastEpisodeProgress_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PodcastEpisodeProgress_PodcastEpisodeId",
            table: "PodcastEpisodeProgress",
            column: "PodcastEpisodeId");

        migrationBuilder.CreateIndex(
            name: "IX_PodcastEpisodeProgress_UserId_PodcastEpisodeId",
            table: "PodcastEpisodeProgress",
            columns: new[] { "UserId", "PodcastEpisodeId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PodcastEpisodeProgress_UserId_UpdatedAt",
            table: "PodcastEpisodeProgress",
            columns: new[] { "UserId", "UpdatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_PodcastEpisodes_PodcastFeedId_Guid",
            table: "PodcastEpisodes",
            columns: new[] { "PodcastFeedId", "Guid" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PodcastEpisodes_PodcastFeedId_PublishedAt",
            table: "PodcastEpisodes",
            columns: new[] { "PodcastFeedId", "PublishedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_PodcastFeedImages_PodcastFeedId_Size",
            table: "PodcastFeedImages",
            columns: new[] { "PodcastFeedId", "Size" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PodcastFeeds_FeedUrl",
            table: "PodcastFeeds",
            column: "FeedUrl",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PodcastSubscriptions_PodcastFeedId",
            table: "PodcastSubscriptions",
            column: "PodcastFeedId");

        migrationBuilder.CreateIndex(
            name: "IX_PodcastSubscriptions_UserId_PodcastFeedId",
            table: "PodcastSubscriptions",
            columns: new[] { "UserId", "PodcastFeedId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PodcastEpisodeProgress");

        migrationBuilder.DropTable(
            name: "PodcastFeedImages");

        migrationBuilder.DropTable(
            name: "PodcastSubscriptions");

        migrationBuilder.DropTable(
            name: "PodcastEpisodes");

        migrationBuilder.DropTable(
            name: "PodcastFeeds");
    }
}
