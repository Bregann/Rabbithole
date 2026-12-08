using Rabbithole.Domain.DTOs.ITunes;

namespace Rabbithole.Domain.Interfaces.Helpers.Podcasts
{
    public interface IPodcastSearchClient
    {
        /// <summary>False until the PodcastSearchUrl setting is added</summary>
        bool IsEnabled { get; }

        /// <summary>Null when search is off</summary>
        Task<ITunesPodcast[]?> Search(string term, int limit);
    }
}
