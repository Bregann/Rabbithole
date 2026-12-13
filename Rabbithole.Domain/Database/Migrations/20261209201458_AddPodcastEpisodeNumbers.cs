using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rabbithole.Domain.Database.Migrations;

/// <inheritdoc />
public partial class _20261209201458_AddPodcastEpisodeNumbers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "EpisodeNumber",
            table: "PodcastEpisodes",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "SeasonNumber",
            table: "PodcastEpisodes",
            type: "integer",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "EpisodeNumber",
            table: "PodcastEpisodes");

        migrationBuilder.DropColumn(
            name: "SeasonNumber",
            table: "PodcastEpisodes");
    }
}
