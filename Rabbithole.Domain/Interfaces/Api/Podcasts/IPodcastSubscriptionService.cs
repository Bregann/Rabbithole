using Rabbithole.Domain.DTOs.Podcasts.Requests;
using Rabbithole.Domain.DTOs.Podcasts.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Podcasts
{
    public interface IPodcastSubscriptionService
    {
        Task<Result<OpenPodcastDto>> OpenPodcast(OpenPodcastRequest request);
        Task<Result<SubscribePodcastDto>> Subscribe(SubscribePodcastRequest request);
        Task<Result> Unsubscribe(UnsubscribePodcastRequest request);
    }
}
