using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.DTOs.Podcasts.Requests;
using Rabbithole.Domain.DTOs.Rss;
using Rabbithole.Domain.Helpers.Images;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Podcasts;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Podcasts
{
    [TestFixture]
    public class PodcastSubscriptionServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private const string FeedUrl = "https://feeds.example.com/kitchen.xml";

        private int _userId;
        private Mock<IPodcastFeedClient> _podcastFeedClient = null!;
        private PodcastSubscriptionService _podcastSubscriptionService = null!;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _podcastFeedClient = MockFactory.CreatePodcastFeedClient();
            _podcastFeedClient.Setup(x => x.GetFeed(FeedUrl)).ReturnsAsync(new RssFeed
            {
                Title = "Kitchen Table",
                Episodes = [new RssEpisode { Guid = "kt-1", Title = "Soup", AudioUrl = "https://cdn.example.com/1.mp3" }]
            });

            var feedSyncService = new PodcastFeedSyncService(DbContext, _podcastFeedClient.Object, MockFactory.CreatePodcastMediaClient().Object, new ImageResizeHelper(), TimeProvider.System);
            _podcastSubscriptionService = new PodcastSubscriptionService(DbContext, feedSyncService, MockFactory.CreateUserContextHelper(_userId).Object, TimeProvider.System);
        }

        [Test]
        public async Task OpenPodcast_ShouldAddThePodcastWithoutFollowingIt()
        {
            // Act
            var result = await _podcastSubscriptionService.OpenPodcast(new OpenPodcastRequest { FeedUrl = FeedUrl });

            // Assert
            Assert.That(result.Success, Is.True);
            var feed = await DbContext.PodcastFeeds.AsNoTracking().SingleAsync();
            Assert.That(result.Value.PodcastId, Is.EqualTo(feed.Id));
            Assert.That(await DbContext.PodcastEpisodes.CountAsync(), Is.EqualTo(1));
            Assert.That(await DbContext.PodcastSubscriptions.AnyAsync(), Is.False);
        }

        [Test]
        public async Task OpenPodcast_WhenStoredUnfollowedAndStale_ShouldRefreshIt()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext, feedUrl: FeedUrl);

            // Act
            var result = await _podcastSubscriptionService.OpenPodcast(new OpenPodcastRequest { FeedUrl = FeedUrl });

            // Assert
            Assert.That(result.Value.PodcastId, Is.EqualTo(podcast.Id));
            Assert.That(await DbContext.PodcastEpisodes.Select(x => x.Guid).ToArrayAsync(), Is.EqualTo(new[] { "kt-1" }));
        }

        [Test]
        public async Task OpenPodcast_WhenSomeoneFollowsIt_ShouldLeaveItToTheScheduledRefresh()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext, feedUrl: FeedUrl);
            await TestDatabaseSeedHelper.SeedPodcastSubscription(DbContext, _userId, podcast.Id);

            // Act
            var result = await _podcastSubscriptionService.OpenPodcast(new OpenPodcastRequest { FeedUrl = FeedUrl });

            // Assert
            Assert.That(result.Value.PodcastId, Is.EqualTo(podcast.Id));
            _podcastFeedClient.Verify(x => x.GetFeed(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task OpenPodcast_WhenTheLinkIsntAFeed_ShouldReturnBadRequest()
        {
            // Act
            var result = await _podcastSubscriptionService.OpenPodcast(new OpenPodcastRequest { FeedUrl = "https://example.com/blog" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("That link isn't a podcast feed"));
        }

        [Test]
        public async Task OpenPodcast_WhenTheTextIsntALink_ShouldReturnBadRequest()
        {
            // Act
            var result = await _podcastSubscriptionService.OpenPodcast(new OpenPodcastRequest { FeedUrl = "kitchen table" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("That doesn't look like a link"));
        }

        [Test]
        public async Task Subscribe_ShouldAddThePodcastAndFollowIt()
        {
            // Act
            var result = await _podcastSubscriptionService.Subscribe(new SubscribePodcastRequest { FeedUrl = $"  {FeedUrl} " });

            // Assert
            Assert.That(result.Success, Is.True);
            var feed = await DbContext.PodcastFeeds.AsNoTracking().SingleAsync();
            Assert.That(result.Value.PodcastId, Is.EqualTo(feed.Id));
            Assert.That(await DbContext.PodcastSubscriptions.AnyAsync(x => x.UserId == _userId && x.PodcastFeedId == feed.Id), Is.True);
        }

        [Test]
        public async Task Subscribe_WhenAlreadyFollowing_ShouldSucceedWithoutFollowingTwice()
        {
            // Arrange
            await _podcastSubscriptionService.Subscribe(new SubscribePodcastRequest { FeedUrl = FeedUrl });

            // Act
            var result = await _podcastSubscriptionService.Subscribe(new SubscribePodcastRequest { FeedUrl = FeedUrl });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(await DbContext.PodcastSubscriptions.CountAsync(), Is.EqualTo(1));
            _podcastFeedClient.Verify(x => x.GetFeed(FeedUrl), Times.Once);
        }

        [Test]
        public async Task Subscribe_WhenSomeoneElseAddedItAlready_ShouldFollowTheSamePodcast()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext, feedUrl: FeedUrl);

            // Act
            var result = await _podcastSubscriptionService.Subscribe(new SubscribePodcastRequest { FeedUrl = FeedUrl });

            // Assert
            Assert.That(result.Value.PodcastId, Is.EqualTo(podcast.Id));
            Assert.That(await DbContext.PodcastFeeds.CountAsync(), Is.EqualTo(1));
        }

        [Test]
        public async Task Subscribe_WhenTheLinkIsntAFeed_ShouldReturnBadRequest()
        {
            // Act
            var result = await _podcastSubscriptionService.Subscribe(new SubscribePodcastRequest { FeedUrl = "https://example.com/blog" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("That link isn't a podcast feed"));
            Assert.That(await DbContext.PodcastSubscriptions.AnyAsync(), Is.False);
        }

        [TestCase("")]
        [TestCase("kitchen table")]
        [TestCase("ftp://feeds.example.com/kitchen.xml")]
        public async Task Subscribe_WhenTheTextIsntALink_ShouldReturnBadRequest(string feedUrl)
        {
            // Act
            var result = await _podcastSubscriptionService.Subscribe(new SubscribePodcastRequest { FeedUrl = feedUrl });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("That doesn't look like a link"));
            _podcastFeedClient.Verify(x => x.GetFeed(It.IsAny<string>()), Times.Never);
        }

        [TestCase("https://feeds.example.com/a.xml", "https://feeds.example.com/a.xml")]
        [TestCase("http://feeds.example.com/a.xml", "http://feeds.example.com/a.xml")]
        [TestCase("feed://feeds.example.com/a.xml", "https://feeds.example.com/a.xml")]
        [TestCase("feeds.example.com/a.xml", "https://feeds.example.com/a.xml")]
        [TestCase("HTTPS://Feeds.Example.com/a.xml", "https://feeds.example.com/a.xml")]
        public void NormaliseFeedUrl_ShouldMakeAnHttpLink(string value, string expected)
        {
            // Act & Assert
            Assert.That(PodcastSubscriptionService.NormaliseFeedUrl(value), Is.EqualTo(expected));
        }

        [Test]
        public async Task Unsubscribe_ShouldStopFollowingAndKeepProgress()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext, feedUrl: FeedUrl);
            var episode = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "kt-1", DateTime.UtcNow);
            await TestDatabaseSeedHelper.SeedPodcastSubscription(DbContext, _userId, podcast.Id);
            await TestDatabaseSeedHelper.SeedEpisodeProgress(DbContext, _userId, episode.Id, 300, false, DateTime.UtcNow);

            // Act
            var result = await _podcastSubscriptionService.Unsubscribe(new UnsubscribePodcastRequest { PodcastId = podcast.Id });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(await DbContext.PodcastSubscriptions.AnyAsync(), Is.False);
            Assert.That(await DbContext.PodcastEpisodeProgress.AnyAsync(), Is.True);
        }

        [Test]
        public async Task Unsubscribe_WhenNotFollowing_ShouldReturnNotFound()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext, feedUrl: FeedUrl);

            // Act
            var result = await _podcastSubscriptionService.Unsubscribe(new UnsubscribePodcastRequest { PodcastId = podcast.Id });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Podcast not found"));
        }
    }
}
