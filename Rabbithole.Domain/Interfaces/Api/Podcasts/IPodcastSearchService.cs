using Rabbithole.Domain.DTOs.Podcasts.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Podcasts
{
    public interface IPodcastSearchService
    {
        Task<Result<SearchPodcastsDto>> SearchPodcasts(string query);
    }
}
