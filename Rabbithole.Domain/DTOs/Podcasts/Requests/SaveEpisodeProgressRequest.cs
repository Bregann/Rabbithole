namespace Rabbithole.Domain.DTOs.Podcasts.Requests
{
    public class SaveEpisodeProgressRequest
    {
        /// <summary>The episode's id as the player knows it, e.g. "episode-12"</summary>
        public required string EpisodeId { get; set; }

        public required int PositionSeconds { get; set; }

        /// <summary>
        /// When the place was reached, for one kept on a device without a connection and sent later: it's ignored if the
        /// episode's place has moved on since (listened to on another device). Null for a place sent as it's reached
        /// </summary>
        public DateTime? ListenedAt { get; set; }
    }
}
