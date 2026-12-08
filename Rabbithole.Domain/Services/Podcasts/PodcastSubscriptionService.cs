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
        public async Task<Result<SubscribePodcastDto>> Subscribe(SubscribePodcastRequest request)
        {
            var feedUrl = NormaliseFeedUrl(request.FeedUrl);

            if (feedUrl == null)
            {
                return Result.Fail<SubscribePodcastDto>("That doesn't look like a link");
            }

            var feed = await podcastFeedSyncService.AddFeed(feedUrl);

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
