using Rabbithole.Domain.DTOs.Library;
using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Podcasts
{
    /// <summary>Episode audio and podcast artwork, served through the player's stream and cover art endpoints</summary>
    public interface IPodcastMediaService
    {
        Task<Result<StreamResult>> StreamEpisode(int episodeId, string? range);
        Task<Result<CoverArtResult>> GetPodcastImage(int podcastId, int size);
    }
}
