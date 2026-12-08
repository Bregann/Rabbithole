using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Podcasts.Responses;
using Rabbithole.Domain.DTOs.Shared;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Podcasts;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Podcasts
{
    public class PodcastBrowseService(AppDbContext context, IUserContextHelper userContextHelper, IPodcastSearchClient podcastSearchClient) : IPodcastBrowseService
    {
        private const int SummaryLength = 280;
        private const int InProgressCount = 10;
        private const int LatestCount = 20;

        public async Task<GetPodcastsDto> GetPodcasts()
        {
            var userId = userContextHelper.GetUserId();

            var podcasts = await context.PodcastSubscriptions
                .Where(x => x.UserId == userId)
                .Select(x => new
                {
                    x.PodcastFeed.Id,
                    x.PodcastFeed.Title,
                    x.PodcastFeed.Author,
                    HasImage = context.PodcastFeedImages.Any(i => i.PodcastFeedId == x.PodcastFeedId),
                    UnplayedCount = x.PodcastFeed.Episodes.Count(e => !context.PodcastEpisodeProgress.Any(p => p.UserId == userId && p.PodcastEpisodeId == e.Id && p.IsPlayed)),
                    LatestEpisodeAt = x.PodcastFeed.Episodes.Max(e => (DateTime?)e.PublishedAt)
                })
                .OrderByDescending(x => x.LatestEpisodeAt)
                .ToArrayAsync();

            var subscribedIds = podcasts.Select(x => x.Id).ToArray();

            var inProgress = await ToEpisodeItems(userId, context.PodcastEpisodeProgress
                .Where(x => x.UserId == userId && !x.IsPlayed && x.PositionSeconds > 0)
                .OrderByDescending(x => x.UpdatedAt)
                .Take(InProgressCount)
                .Select(x => x.PodcastEpisode));

            // Episodes not started yet: anything begun is in "Continue listening" already
            var latest = await ToEpisodeItems(userId, context.PodcastEpisodes
                .Where(x => subscribedIds.Contains(x.PodcastFeedId) && !context.PodcastEpisodeProgress.Any(p => p.UserId == userId && p.PodcastEpisodeId == x.Id))
                .OrderByDescending(x => x.PublishedAt)
                .Take(LatestCount));

            return new GetPodcastsDto
            {
                CanSearch = podcastSearchClient.IsEnabled,
                Podcasts = [.. podcasts.Select(x => new PodcastSummaryItem
                {
                    Id = x.Id,
                    Title = x.Title,
                    Author = x.Author,
                    CoverArtId = x.HasImage ? x.Id.ToPodcastCoverArtId() : null,
                    UnplayedCount = x.UnplayedCount,
                    LatestEpisodeAt = x.LatestEpisodeAt
                })],
                InProgress = inProgress,
                Latest = latest
            };
        }

        public async Task<Result<GetPodcastDto>> GetPodcast(int podcastId)
        {
            var userId = userContextHelper.GetUserId();

            var podcast = await context.PodcastFeeds
                .Where(x => x.Id == podcastId)
                .Select(x => new
                {
                    x.Id,
                    x.FeedUrl,
                    x.Title,
                    x.Author,
                    x.Description,
                    x.WebsiteUrl,
                    x.LastRefreshedAt,
                    HasImage = context.PodcastFeedImages.Any(i => i.PodcastFeedId == x.Id),
                    IsSubscribed = context.PodcastSubscriptions.Any(s => s.UserId == userId && s.PodcastFeedId == x.Id)
                })
                .FirstOrDefaultAsync();

            if (podcast == null)
            {
                return Result.NotFoundFail<GetPodcastDto>("Podcast not found");
            }

            var episodes = await ToEpisodeItems(userId, context.PodcastEpisodes.Where(x => x.PodcastFeedId == podcastId).OrderByDescending(x => x.PublishedAt));

            return Result.Ok(new GetPodcastDto
            {
                Id = podcast.Id,
                FeedUrl = podcast.FeedUrl,
                Title = podcast.Title,
                Author = podcast.Author,
                Description = podcast.Description,
                WebsiteUrl = podcast.WebsiteUrl,
                CoverArtId = podcast.HasImage ? podcast.Id.ToPodcastCoverArtId() : null,
                IsSubscribed = podcast.IsSubscribed,
                LastRefreshedAt = podcast.LastRefreshedAt,
                Episodes = episodes
            });
        }

        /// <summary>The episodes in the query's order, with this user's progress on each</summary>
        private async Task<PodcastEpisodeItem[]> ToEpisodeItems(int userId, IQueryable<PodcastEpisode> episodes)
        {
            var rows = await episodes
                .Select(x => new
                {
                    x.Id,
                    x.PodcastFeedId,
                    PodcastTitle = x.PodcastFeed.Title,
                    x.Title,
                    Summary = x.Description == null ? null : x.Description.Substring(0, SummaryLength + 1),
                    x.PublishedAt,
                    x.DurationSeconds,
                    x.ContentType,
                    HasImage = context.PodcastFeedImages.Any(i => i.PodcastFeedId == x.PodcastFeedId),
                    Progress = context.PodcastEpisodeProgress
                        .Where(p => p.UserId == userId && p.PodcastEpisodeId == x.Id)
                        .Select(p => new { p.PositionSeconds, p.IsPlayed })
                        .FirstOrDefault()
                })
                .ToArrayAsync();

            return [.. rows.Select(x => new PodcastEpisodeItem
            {
                Id = x.Id.ToEpisodeMediaId(),
                PodcastId = x.PodcastFeedId,
                PodcastTitle = x.PodcastTitle,
                Title = x.Title,
                Summary = Shorten(x.Summary),
                PublishedAt = DateTime.SpecifyKind(x.PublishedAt, DateTimeKind.Utc),
                DurationSeconds = x.DurationSeconds,
                CoverArtId = x.HasImage ? x.PodcastFeedId.ToPodcastCoverArtId() : null,
                ContentType = x.ContentType,
                PositionSeconds = x.Progress?.PositionSeconds ?? 0,
                IsPlayed = x.Progress?.IsPlayed ?? false
            })];
        }

        /// <summary>Cut at a word, with an ellipsis, when the description is longer than the summary</summary>
        private static string? Shorten(string? text)
        {
            if (text == null || text.Length <= SummaryLength)
            {
                return text;
            }

            var cut = text[..SummaryLength];
            var lastSpace = cut.LastIndexOf(' ');
            return $"{(lastSpace > SummaryLength / 2 ? cut[..lastSpace] : cut).TrimEnd(',', '.', ';', ':', ' ')}…";
        }
    }
}
