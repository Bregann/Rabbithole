using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Library;
using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.Interfaces.Api.Podcasts;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Podcasts
{
    public class PodcastMediaService(AppDbContext context, IPodcastMediaClient podcastMediaClient) : IPodcastMediaService
    {
        public async Task<Result<StreamResult>> StreamEpisode(int episodeId, string? range)
        {
            var episode = await context.PodcastEpisodes
                .Where(x => x.Id == episodeId)
                .Select(x => new { x.AudioUrl, x.ContentType })
                .FirstOrDefaultAsync();

            if (episode == null)
            {
                return Result.NotFoundFail<StreamResult>("Episode not found");
            }

            var file = await podcastMediaClient.GetAudio(episode.AudioUrl, range);

            if (file == null)
            {
                return Result.NotFoundFail<StreamResult>("This episode is no longer available");
            }

            // Plenty of hosts serve audio as a generic download; the feed says what it really is
            var contentType = file.ContentType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase)
                ? file.ContentType
                : episode.ContentType ?? "audio/mpeg";

            return Result.Ok(new StreamResult
            {
                Content = file.Content,
                ContentType = contentType,
                ContentLength = file.ContentLength,
                ContentRange = file.ContentRange,
                IsPartial = file.IsPartial,
                AcceptsRanges = file.AcceptsRanges
            });
        }

        /// <summary>The smallest stored size that's big enough, or the biggest there is</summary>
        public async Task<Result<CoverArtResult>> GetPodcastImage(int podcastId, int size)
        {
            var images = await context.PodcastFeedImages
                .Where(x => x.PodcastFeedId == podcastId)
                .OrderBy(x => x.Size)
                .Select(x => new { x.Size, x.Data, x.ContentType })
                .ToArrayAsync();

            var image = images.FirstOrDefault(x => x.Size >= size) ?? images.LastOrDefault();

            if (image == null)
            {
                return Result.NotFoundFail<CoverArtResult>("Cover art not found");
            }

            return Result.Ok(new CoverArtResult { Content = new MemoryStream(image.Data, false), ContentType = image.ContentType });
        }
    }
}
