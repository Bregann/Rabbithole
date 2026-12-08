using Rabbithole.Domain.DTOs.Podcasts.Requests;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Podcasts
{
    public interface IPodcastRefreshService
    {
        /// <summary>The hourly job: checks every podcast someone follows for new episodes</summary>
        Task RefreshAllFeeds();

        Task<Result> RefreshPodcast(RefreshPodcastRequest request);
    }
}
