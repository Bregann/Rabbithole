using Moq;
using Rabbithole.Domain.DTOs.Podcasts.Requests;
using Rabbithole.Domain.DTOs.Rss;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Images;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Podcasts;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Podcasts
{
    [TestFixture]
    public class PodcastRefreshServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private int _userId;
        private Mock<IPodcastFeedClient> _podcastFeedClient = null!;
        private PodcastRefreshService _podcastRefreshService = null!;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _podcastFeedClient = MockFactory.CreatePodcastFeedClient();
            var feedSyncService = new PodcastFeedSyncService(DbContext, _podcastFeedClient.Object, MockFactory.CreatePodcastMediaClient().Object, new ImageResizeHelper(), TimeProvider.System);
            _podcastRefreshService = new PodcastRefreshService(DbContext, feedSyncService);
        }

        private static RssFeed Feed(string title) => new() { Title = title, Episodes = [new RssEpisode { Guid = $"{title}-new", Title = "New", AudioUrl = "https://cdn.example.com/new.mp3" }] };

        [Test]
        public async Task RefreshAllFeeds_ShouldRefreshFollowedPodcastsAndCarryOnPastOnesThatFail()
        {
            // Arrange
            var failing = await TestDatabaseSeedHelper.SeedPodcast(DbContext, "Failing", "https://feeds.example.com/failing.xml");
            var working = await TestDatabaseSeedHelper.SeedPodcast(DbContext, "Working", "https://feeds.example.com/working.xml");
            var unfollowed = await TestDatabaseSeedHelper.SeedPodcast(DbContext, "Unfollowed", "https://feeds.example.com/unfollowed.xml");
            await TestDatabaseSeedHelper.SeedPodcastSubscription(DbContext, _userId, failing.Id);
            await TestDatabaseSeedHelper.SeedPodcastSubscription(DbContext, _userId, working.Id);
            _podcastFeedClient.Setup(x => x.GetFeed(failing.FeedUrl)).ThrowsAsync(new ExternalServiceException("down"));
            _podcastFeedClient.Setup(x => x.GetFeed(working.FeedUrl)).ReturnsAsync(Feed("Working"));

            // Act
            await _podcastRefreshService.RefreshAllFeeds();

            // Assert
            Assert.That(DbContext.PodcastEpisodes.Count(x => x.PodcastFeedId == working.Id), Is.EqualTo(1));
            _podcastFeedClient.Verify(x => x.GetFeed(failing.FeedUrl), Times.Once);
            _podcastFeedClient.Verify(x => x.GetFeed(unfollowed.FeedUrl), Times.Never);
        }

        [Test]
        public async Task RefreshPodcast_ShouldFetchNewEpisodes()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);
            _podcastFeedClient.Setup(x => x.GetFeed(podcast.FeedUrl)).ReturnsAsync(Feed("Test"));

            // Act
            var result = await _podcastRefreshService.RefreshPodcast(new RefreshPodcastRequest { PodcastId = podcast.Id });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(DbContext.PodcastEpisodes.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task RefreshPodcast_WhenTheFeedHasGone_ShouldReturnBadRequest()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);

            // Act
            var result = await _podcastRefreshService.RefreshPodcast(new RefreshPodcastRequest { PodcastId = podcast.Id });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("This podcast's feed has gone, so there's nothing new to fetch"));
        }

        [Test]
        public async Task RefreshPodcast_WhenTheHostCantBeReached_ShouldReturnBadRequest()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);
            _podcastFeedClient.Setup(x => x.GetFeed(podcast.FeedUrl)).ThrowsAsync(new ExternalServiceException("down"));

            // Act
            var result = await _podcastRefreshService.RefreshPodcast(new RefreshPodcastRequest { PodcastId = podcast.Id });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Couldn't reach this podcast's host. Try again later"));
        }

        [Test]
        public async Task RefreshPodcast_WhenThePodcastIsMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _podcastRefreshService.RefreshPodcast(new RefreshPodcastRequest { PodcastId = 999 });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Podcast not found"));
        }
    }
}
