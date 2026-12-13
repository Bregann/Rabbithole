namespace Rabbithole.Domain.DTOs.Podcasts.Requests
{
    public class SaveEpisodeProgressRequest
    {
        /// <summary>The episode's id as the player knows it, e.g. "episode-12"</summary>
        public required string EpisodeId { get; set; }

        public required int PositionSeconds { get; set; }
    }
}
