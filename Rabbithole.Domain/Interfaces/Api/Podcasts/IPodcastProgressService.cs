using Rabbithole.Domain.DTOs.Podcasts.Requests;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Podcasts
{
    public interface IPodcastProgressService
    {
        Task<Result> SaveEpisodeProgress(SaveEpisodeProgressRequest request);
        Task<Result> SetEpisodePlayed(SetEpisodePlayedRequest request);
    }
}
