using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.DTOs.Podcasts;
using Rabbithole.Domain.DTOs.Rss;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Images;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Podcasts;
using Rabbithole.Tests.Infrastructure;
using SkiaSharp;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Podcasts
{
    [TestFixture]
    public class PodcastFeedSyncServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private const string FeedUrl = "https://feeds.example.com/kitchen.xml";
        private static readonly DateTime _now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        private Mock<IPodcastFeedClient> _podcastFeedClient = null!;
        private Mock<IPodcastMediaClient> _podcastMediaClient = null!;
        private PodcastFeedSyncService _podcastFeedSyncService = null!;

        protected override Task CustomSetUp()
        {
            _podcastFeedClient = MockFactory.CreatePodcastFeedClient();
            _podcastMediaClient = MockFactory.CreatePodcastMediaClient();
            _podcastFeedSyncService = new PodcastFeedSyncService(DbContext, _podcastFeedClient.Object, _podcastMediaClient.Object, new ImageResizeHelper(),
                MockFactory.CreateTimeProvider(_now).Object);
            return Task.CompletedTask;
        }

        private static byte[] Png()
        {
            using var surface = SKSurface.Create(new SKImageInfo(800, 800));
            surface.Canvas.Clear(SKColors.Coral);
            using var image = surface.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }

        private static RssEpisode Episode(string guid, DateTime? publishedAt = null, int duration = 600) => new()
        {
            Guid = guid,
            Title = $"Episode {guid}",
            Description = $"About {guid}",
            PublishedAt = publishedAt,
            DurationSeconds = duration,
            AudioUrl = $"https://cdn.example.com/{guid}.mp3",
            ContentType = "audio/mpeg"
        };

        private void SetUpFeed(string? imageUrl, params RssEpisode[] episodes)
        {
            _podcastFeedClient.Setup(x => x.GetFeed(FeedUrl)).ReturnsAsync(new RssFeed
            {
                Title = "Kitchen Table",
                Author = "Juno Grey",
                Description = "Recipes",
                WebsiteUrl = "https://kitchen.example.com/",
                ImageUrl = imageUrl,
                Episodes = episodes
            });
        }

        [Test]
        public async Task AddFeed_ShouldStoreThePodcastItsEpisodesAndResizedArtwork()
        {
            // Arrange
            SetUpFeed("https://cdn.example.com/art.png", Episode("kt-2", new DateTime(2026, 5, 20, 0, 0, 0, DateTimeKind.Utc)), Episode("kt-1", null));
            _podcastMediaClient.Setup(x => x.GetImage("https://cdn.example.com/art.png")).ReturnsAsync(new RemoteImage { Data = Png(), ContentType = "image/png" });

            // Act
            var result = await _podcastFeedSyncService.AddFeed(FeedUrl);

            // Assert
            Assert.That(result.Success, Is.True);
            var feed = await DbContext.PodcastFeeds.AsNoTracking().SingleAsync();
            Assert.That(result.Value, Is.EqualTo(feed.Id));
            Assert.That(feed.Title, Is.EqualTo("Kitchen Table"));
            Assert.That(feed.Author, Is.EqualTo("Juno Grey"));
            Assert.That(feed.LastRefreshedAt, Is.EqualTo(_now));

            var episodes = await DbContext.PodcastEpisodes.AsNoTracking().OrderBy(x => x.Guid).ToArrayAsync();
            Assert.That(episodes.Select(x => x.Guid), Is.EqualTo(new[] { "kt-1", "kt-2" }));
            Assert.That(episodes[0].PublishedAt, Is.EqualTo(_now), "An episode with no date gets the time it was found");
            Assert.That(episodes[1].DurationSeconds, Is.EqualTo(600));

            var sizes = await DbContext.PodcastFeedImages.AsNoTracking().OrderBy(x => x.Size).Select(x => x.Size).ToArrayAsync();
            Assert.That(sizes, Is.EqualTo(PodcastFeedSyncService.ImageSizes));
        }

        [Test]
        public async Task AddFeed_WhenAlreadyAdded_ShouldReturnItWithoutFetching()
        {
            // Arrange
            var existing = await TestDatabaseSeedHelper.SeedPodcast(DbContext, feedUrl: FeedUrl);

            // Act
            var result = await _podcastFeedSyncService.AddFeed(FeedUrl);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value, Is.EqualTo(existing.Id));
            _podcastFeedClient.Verify(x => x.GetFeed(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task AddFeed_WhenTheArtworkCantBeFetched_ShouldStillAddThePodcast()
        {
            // Arrange
            SetUpFeed("https://cdn.example.com/art.png", Episode("kt-1"));
            _podcastMediaClient.Setup(x => x.GetImage(It.IsAny<string>())).ThrowsAsync(new ExternalServiceException("down"));

            // Act
            var result = await _podcastFeedSyncService.AddFeed(FeedUrl);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(await DbContext.PodcastEpisodes.CountAsync(), Is.EqualTo(1));
            Assert.That(await DbContext.PodcastFeedImages.AnyAsync(), Is.False);
        }

        [Test]
        public async Task AddFeed_WhenTheFeedRepeatsAnItem_ShouldKeepTheFirst()
        {
            // Arrange
            SetUpFeed(null, Episode("kt-1", duration: 100), Episode("kt-1", duration: 200));

            // Act
            await _podcastFeedSyncService.AddFeed(FeedUrl);

            // Assert
            var episode = await DbContext.PodcastEpisodes.AsNoTracking().SingleAsync();
            Assert.That(episode.DurationSeconds, Is.EqualTo(100));
        }

        [Test]
        public async Task AddFeed_WhenTheLinkIsntAFeed_ShouldReturnBadRequest()
        {
            // Act
            var result = await _podcastFeedSyncService.AddFeed("https://example.com/blog");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("That link isn't a podcast feed"));
            Assert.That(await DbContext.PodcastFeeds.AnyAsync(), Is.False);
        }

        [Test]
        public async Task AddFeed_WhenTheHostCantBeReached_ShouldReturnBadRequest()
        {
            // Arrange
            _podcastFeedClient.Setup(x => x.GetFeed(FeedUrl)).ThrowsAsync(new ExternalServiceException("Could not reach feeds.example.com"));

            // Act
            var result = await _podcastFeedSyncService.AddFeed(FeedUrl);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Couldn't reach that link. Check it and try again"));
        }

        [Test]
        public async Task RefreshFeed_ShouldAddNewEpisodesUpdateKnownOnesAndKeepOnesThatDroppedOut()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext, feedUrl: FeedUrl);
            var kept = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "kt-1", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), 100);
            var dropped = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "kt-0", new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            SetUpFeed(null, Episode("kt-2", new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc)), Episode("kt-1", duration: 0));

            // Act
            var refreshed = await _podcastFeedSyncService.RefreshFeed(podcast.Id);

            // Assert
            Assert.That(refreshed, Is.True);
            var episodes = await DbContext.PodcastEpisodes.AsNoTracking().OrderBy(x => x.Guid).ToArrayAsync();
            Assert.That(episodes.Select(x => x.Guid), Is.EqualTo(new[] { "kt-0", "kt-1", "kt-2" }));
            Assert.That(episodes[0].Id, Is.EqualTo(dropped.Id));
            Assert.That(episodes[1].Id, Is.EqualTo(kept.Id));
            Assert.That(episodes[1].Title, Is.EqualTo("Episode kt-1"));
            Assert.That(episodes[1].DurationSeconds, Is.EqualTo(100), "A feed that stops giving a duration keeps the one known");
            Assert.That(episodes[1].PublishedAt, Is.EqualTo(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That((await DbContext.PodcastFeeds.AsNoTracking().SingleAsync()).LastRefreshedAt, Is.EqualTo(_now));
        }

        [Test]
        public async Task RefreshFeed_ShouldStoreAndUpdateSeasonAndEpisodeNumbers()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext, feedUrl: FeedUrl);
            await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "kt-1", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            var renumbered = Episode("kt-1");
            renumbered.SeasonNumber = 1;
            renumbered.EpisodeNumber = 1;
            var added = Episode("kt-2");
            added.SeasonNumber = 1;
            added.EpisodeNumber = 2;
            SetUpFeed(null, added, renumbered);

            // Act
            await _podcastFeedSyncService.RefreshFeed(podcast.Id);

            // Assert
            var episodes = await DbContext.PodcastEpisodes.AsNoTracking().OrderBy(x => x.Guid).ToArrayAsync();
            Assert.That(episodes.Select(x => (x.SeasonNumber, x.EpisodeNumber)), Is.EqualTo(new (int?, int?)[] { (1, 1), (1, 2) }));
        }

        [Test]
        public async Task RefreshFeed_WhenTheArtworkChanged_ShouldReplaceIt()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext, feedUrl: FeedUrl, imageUrl: "https://cdn.example.com/old.png");
            await TestDatabaseSeedHelper.SeedPodcastImage(DbContext, podcast.Id, 160, [1]);
            SetUpFeed("https://cdn.example.com/new.png");
            _podcastMediaClient.Setup(x => x.GetImage("https://cdn.example.com/new.png")).ReturnsAsync(new RemoteImage { Data = Png(), ContentType = "image/png" });

            // Act
            await _podcastFeedSyncService.RefreshFeed(podcast.Id);

            // Assert
            var images = await DbContext.PodcastFeedImages.AsNoTracking().ToArrayAsync();
            Assert.That(images, Has.Length.EqualTo(PodcastFeedSyncService.ImageSizes.Length));
            Assert.That(images.All(x => x.Data.Length > 1), Is.True);
        }

        [Test]
        public async Task RefreshFeed_WhenTheArtworkIsUnchanged_ShouldNotFetchItAgain()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext, feedUrl: FeedUrl, imageUrl: "https://cdn.example.com/art.png");
            await TestDatabaseSeedHelper.SeedPodcastImage(DbContext, podcast.Id, 160, [1]);
            SetUpFeed("https://cdn.example.com/art.png");

            // Act
            await _podcastFeedSyncService.RefreshFeed(podcast.Id);

            // Assert
            _podcastMediaClient.Verify(x => x.GetImage(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task RefreshFeed_WhenTheFeedHasGone_ShouldReturnFalse()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext, feedUrl: FeedUrl);

            // Act
            var refreshed = await _podcastFeedSyncService.RefreshFeed(podcast.Id);

            // Assert
            Assert.That(refreshed, Is.False);
        }

        [Test]
        public async Task RefreshFeed_WhenThePodcastIsMissing_ShouldReturnFalse()
        {
            // Act
            var refreshed = await _podcastFeedSyncService.RefreshFeed(999);

            // Assert
            Assert.That(refreshed, Is.False);
            _podcastFeedClient.Verify(x => x.GetFeed(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task RefreshFeed_WhenTheHostCantBeReached_ShouldThrowExternalServiceException()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext, feedUrl: FeedUrl);
            _podcastFeedClient.Setup(x => x.GetFeed(FeedUrl)).ThrowsAsync(new ExternalServiceException("down"));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _podcastFeedSyncService.RefreshFeed(podcast.Id));
        }
    }
}
