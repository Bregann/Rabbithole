using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Rss;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Podcasts;
using Rabbithole.Domain.Interfaces.Helpers.Images;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Podcasts
{
    public class PodcastFeedSyncService(AppDbContext context, IPodcastFeedClient podcastFeedClient, IPodcastMediaClient podcastMediaClient,
        IImageResizeHelper imageResizeHelper, TimeProvider timeProvider) : IPodcastFeedSyncService
    {
        /// <summary>The sizes the app shows covers at: lists and grids, then headers and the player</summary>
        public static readonly int[] ImageSizes = [160, 600];

        private const int MaxTitleLength = 1000;
        private const int MaxUrlLength = 2048;

        public async Task<Result<int>> AddFeed(string feedUrl)
        {
            var existingId = await context.PodcastFeeds.Where(x => x.FeedUrl == feedUrl).Select(x => (int?)x.Id).FirstOrDefaultAsync();

            if (existingId != null)
            {
                return Result.Ok(existingId.Value);
            }

            RssFeed? rss;

            try
            {
                rss = await podcastFeedClient.GetFeed(feedUrl);
            }
            catch (ExternalServiceException)
            {
                return Result.Fail<int>("Couldn't reach that link. Check it and try again");
            }

            if (rss == null)
            {
                return Result.Fail<int>("That link isn't a podcast feed");
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;
            var feed = new PodcastFeed { FeedUrl = feedUrl, Title = rss.Title, CreatedAt = now, LastRefreshedAt = now };
            ApplyDetails(feed, rss);
            context.PodcastFeeds.Add(feed);
            await context.SaveChangesAsync();

            await AddEpisodes(feed.Id, rss, [], now);
            await SaveImages(feed);

            Log.Information($"[Podcasts] Added {feed.Title} ({feedUrl}) with {rss.Episodes.Length} episodes");
            return Result.Ok(feed.Id);
        }

        public async Task<bool> RefreshFeed(int podcastId)
        {
            var feed = await context.PodcastFeeds.FirstOrDefaultAsync(x => x.Id == podcastId);

            if (feed == null)
            {
                return false;
            }

            var rss = await podcastFeedClient.GetFeed(feed.FeedUrl);

            if (rss == null)
            {
                Log.Warning($"[Podcasts] {feed.FeedUrl} is no longer a podcast feed");
                return false;
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;
            var previousImageUrl = feed.ImageUrl;
            ApplyDetails(feed, rss);
            feed.LastRefreshedAt = now;

            var existing = await context.PodcastEpisodes.Where(x => x.PodcastFeedId == feed.Id).ToDictionaryAsync(x => x.Guid);
            var added = await AddEpisodes(feed.Id, rss, existing, now);

            if (feed.ImageUrl != previousImageUrl || !await context.PodcastFeedImages.AnyAsync(x => x.PodcastFeedId == feed.Id))
            {
                await SaveImages(feed);
            }

            if (added > 0)
            {
                Log.Information($"[Podcasts] {added} new episodes of {feed.Title}");
            }

            return true;
        }

        private static void ApplyDetails(PodcastFeed feed, RssFeed rss)
        {
            feed.Title = rss.Title.Truncate(500);
            feed.Author = rss.Author.Truncate(500);
            feed.Description = rss.Description;
            feed.WebsiteUrl = rss.WebsiteUrl?.Length > MaxUrlLength ? null : rss.WebsiteUrl;
            feed.ImageUrl = rss.ImageUrl?.Length > MaxUrlLength ? null : rss.ImageUrl;
        }

        /// <summary>
        /// Adds the feed's new episodes and updates the ones already stored (feeds fix typos and move files). Episodes that
        /// have dropped out of the feed are kept, so nobody's progress on them is lost. Returns how many were new
        /// </summary>
        private async Task<int> AddEpisodes(int feedId, RssFeed rss, Dictionary<string, PodcastEpisode> existing, DateTime now)
        {
            var added = 0;

            // Feeds do repeat items now and then; the first copy wins
            foreach (var item in rss.Episodes.Where(x => x.Guid.Length <= MaxUrlLength && x.AudioUrl.Length <= MaxUrlLength).DistinctBy(x => x.Guid))
            {
                if (existing.TryGetValue(item.Guid, out var episode))
                {
                    episode.Title = item.Title.Truncate(MaxTitleLength);
                    episode.Description = item.Description;
                    episode.AudioUrl = item.AudioUrl;
                    episode.ContentType = item.ContentType?.Length > 100 ? null : item.ContentType;
                    episode.DurationSeconds = item.DurationSeconds > 0 ? item.DurationSeconds : episode.DurationSeconds;
                    episode.PublishedAt = item.PublishedAt ?? episode.PublishedAt;
                    episode.SeasonNumber = item.SeasonNumber;
                    episode.EpisodeNumber = item.EpisodeNumber;
                    continue;
                }

                context.PodcastEpisodes.Add(new PodcastEpisode
                {
                    PodcastFeedId = feedId,
                    Guid = item.Guid,
                    Title = item.Title.Truncate(MaxTitleLength),
                    Description = item.Description,
                    AudioUrl = item.AudioUrl,
                    ContentType = item.ContentType?.Length > 100 ? null : item.ContentType,
                    DurationSeconds = item.DurationSeconds,
                    SeasonNumber = item.SeasonNumber,
                    EpisodeNumber = item.EpisodeNumber,
                    PublishedAt = item.PublishedAt ?? now
                });

                added++;
            }

            await context.SaveChangesAsync();
            return added;
        }

        /// <summary>Artwork is nice to have: a podcast without it (or with a broken link) is still added</summary>
        private async Task SaveImages(PodcastFeed feed)
        {
            await context.PodcastFeedImages.Where(x => x.PodcastFeedId == feed.Id).ExecuteDeleteAsync();

            if (feed.ImageUrl == null)
            {
                return;
            }

            try
            {
                var image = await podcastMediaClient.GetImage(feed.ImageUrl);

                if (image == null)
                {
                    return;
                }

                foreach (var size in ImageSizes)
                {
                    var resized = imageResizeHelper.ResizeToSquareJpeg(image.Data, size);

                    if (resized == null)
                    {
                        Log.Warning($"[Podcasts] The artwork for {feed.Title} isn't an image");
                        return;
                    }

                    context.PodcastFeedImages.Add(new PodcastFeedImage { PodcastFeedId = feed.Id, Size = size, Data = resized, ContentType = "image/jpeg" });
                }

                await context.SaveChangesAsync();
            }
            catch (ExternalServiceException ex)
            {
                Log.Warning($"[Podcasts] Couldn't fetch the artwork for {feed.Title}: {ex.Message}");
            }
        }
    }
}
