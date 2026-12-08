namespace Rabbithole.Domain.DTOs.Discover.Responses
{
    public class GetDiscoverFeaturesDto
    {
        /// <summary>Deezer is set up: the artist graph, related artists and previews</summary>
        public required bool GraphEnabled { get; set; }

        /// <summary>Lidarr is set up: requests and interactive search</summary>
        public required bool RequestsEnabled { get; set; }

        /// <summary>slskd is set up: the Soulseek connection status</summary>
        public required bool SoulseekStatusEnabled { get; set; }

        /// <summary>The YouTube download folder is set up: pasting YouTube links on the Requests page</summary>
        public required bool YouTubeEnabled { get; set; }
    }
}
