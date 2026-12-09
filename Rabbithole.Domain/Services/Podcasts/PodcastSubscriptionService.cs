using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Podcasts.Requests;
using Rabbithole.Domain.DTOs.Podcasts.Responses;
using Rabbithole.Domain.Interfaces.Api.Podcasts;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Podcasts
{
    public class PodcastSubscriptionService(AppDbContext context, IPodcastFeedSyncService podcastFeedSyncService, IUserContextHelper userContextHelper,
        TimeProvider timeProvider) : IPodcastSubscriptionService
    {
        /// <summary>A podcast unfollowed for this long is refreshed when it's opened</summary>
        public static readonly TimeSpan UnfollowedRefreshAfter = TimeSpan.FromHours(1);

        /// <summary>
        /// Stores the podcast without following it, so its episodes can be looked through before deciding. Nobody
        /// following it means the scheduled refresh skips it, so one opened a while ago is refreshed first
        /// </summary>
        public async Task<Result<OpenPodcastDto>> OpenPodcast(OpenPodcastRequest request)
        {
            var feed = await AddFeed(request.FeedUrl);

            if (!feed.Success)
            {
                return Result.Fail<OpenPodcastDto>(feed.Error!);
            }

            var cutoff = timeProvider.GetUtcNow().UtcDateTime - UnfollowedRefreshAfter;
            var stale = await context.PodcastFeeds.AnyAsync(x => x.Id == feed.Value && x.LastRefreshedAt < cutoff && !context.PodcastSubscriptions.Any(s => s.PodcastFeedId == x.Id));

            if (stale)
            {
                await podcastFeedSyncService.RefreshFeed(feed.Value);
            }

            return Result.Ok(new OpenPodcastDto { PodcastId = feed.Value });
        }

        public async Task<Result<SubscribePodcastDto>> Subscribe(SubscribePodcastRequest request)
        {
            var feed = await AddFeed(request.FeedUrl);

            if (!feed.Success)
            {
                return Result.Fail<SubscribePodcastDto>(feed.Error!);
            }

            var userId = userContextHelper.GetUserId();

            // Following a podcast twice is harmless, so a second tap (or a second device) just succeeds
            if (!await context.PodcastSubscriptions.AnyAsync(x => x.UserId == userId && x.PodcastFeedId == feed.Value))
            {
                context.PodcastSubscriptions.Add(new PodcastSubscription { UserId = userId, PodcastFeedId = feed.Value, SubscribedAt = timeProvider.GetUtcNow().UtcDateTime });
                await context.SaveChangesAsync();
                Log.Information($"[Podcasts] {userContextHelper.GetUsername()} followed podcast {feed.Value}");
            }

            return Result.Ok(new SubscribePodcastDto { PodcastId = feed.Value });
        }

        /// <summary>Progress is kept, so following the podcast again picks up where the user left off</summary>
        public async Task<Result> Unsubscribe(UnsubscribePodcastRequest request)
        {
            var userId = userContextHelper.GetUserId();
            var removed = await context.PodcastSubscriptions.Where(x => x.UserId == userId && x.PodcastFeedId == request.PodcastId).ExecuteDeleteAsync();

            return removed == 0 ? Result.NotFoundFail("Podcast not found") : Result.Ok();
        }

        /// <summary>The podcast's id, adding it from its feed when Rabbithole doesn't have it yet</summary>
        private async Task<Result<int>> AddFeed(string link)
        {
            var feedUrl = NormaliseFeedUrl(link);

            return feedUrl == null
                ? Result.Fail<int>("That doesn't look like a link")
                : await podcastFeedSyncService.AddFeed(feedUrl);
        }

        /// <summary>
        /// An http(s) link, as directories and podcast sites give them. "feed://" (still used by some sites) means the same
        /// feed over https; a link pasted without its scheme gets https too
        /// </summary>
        public static string? NormaliseFeedUrl(string value)
        {
            var text = value.Trim();

            if (text.StartsWith("feed://", StringComparison.OrdinalIgnoreCase))
            {
                text = $"https://{text["feed://".Length..]}";
            }
            else if (!text.Contains("://", StringComparison.Ordinal))
            {
                text = $"https://{text}";
            }

            return Uri.TryCreate(text, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) && uri.Host.Contains('.')
                ? uri.AbsoluteUri
                : null;
        }
    }
}
