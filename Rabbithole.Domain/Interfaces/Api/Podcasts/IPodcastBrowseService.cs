using Rabbithole.Domain.DTOs.Podcasts.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Podcasts
{
    public interface IPodcastBrowseService
    {
        Task<GetPodcastsDto> GetPodcasts();
        Task<Result<GetPodcastDto>> GetPodcast(int podcastId);
    }
}
