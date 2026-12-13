using Moq;
using Rabbithole.Domain.DTOs.ITunes;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Podcasts;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Podcasts
{
    [TestFixture]
    public class PodcastSearchServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private int _userId;
        private Mock<IPodcastSearchClient> _podcastSearchClient = null!;
        private PodcastSearchService _podcastSearchService = null!;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _podcastSearchClient = MockFactory.CreatePodcastSearchClient();
            _podcastSearchService = new PodcastSearchService(DbContext, _podcastSearchClient.Object, MockFactory.CreateUserContextHelper(_userId).Object);
        }

        [Test]
        public async Task SearchPodcasts_ShouldReturnPodcastsWithFeedsAndMarkOnesAlreadyAdded()
        {
            // Arrange
            var followed = await TestDatabaseSeedHelper.SeedPodcast(DbContext, "Followed", "https://feeds.example.com/followed.xml");
            var known = await TestDatabaseSeedHelper.SeedPodcast(DbContext, "Known", "https://feeds.example.com/known.xml");
            await TestDatabaseSeedHelper.SeedPodcastSubscription(DbContext, _userId, followed.Id);
            _podcastSearchClient.Setup(x => x.Search("kitchen", It.IsAny<int>())).ReturnsAsync(
            [
                new ITunesPodcast { CollectionName = "Followed", ArtistName = "A", FeedUrl = "https://feeds.example.com/followed.xml", ArtworkUrl600 = "https://img.example.com/600.jpg" },
                new ITunesPodcast { CollectionName = "Known", FeedUrl = "https://feeds.example.com/known.xml", ArtworkUrl100 = "https://img.example.com/100.jpg" },
                new ITunesPodcast { CollectionName = "New", FeedUrl = "https://feeds.example.com/new.xml" },
                new ITunesPodcast { CollectionName = "Duplicate", FeedUrl = "https://feeds.example.com/new.xml" },
                new ITunesPodcast { CollectionName = "No feed" }
            ]);

            // Act
            var result = await _podcastSearchService.SearchPodcasts("  kitchen ");

            // Assert
            Assert.That(result.Success, Is.True);
            var results = result.Value.Results;
            Assert.That(results.Select(x => x.Title), Is.EqualTo(new[] { "Followed", "Known", "New" }));
            Assert.That(results[0].IsSubscribed, Is.True);
            Assert.That(results[0].PodcastId, Is.EqualTo(followed.Id));
            Assert.That(results[0].ImageUrl, Is.EqualTo("https://img.example.com/600.jpg"));
            Assert.That(results[1].IsSubscribed, Is.False);
            Assert.That(results[1].PodcastId, Is.EqualTo(known.Id));
            Assert.That(results[1].ImageUrl, Is.EqualTo("https://img.example.com/100.jpg"));
            Assert.That(results[2].PodcastId, Is.Null);
        }

        [Test]
        public async Task SearchPodcasts_WhenTheQueryIsBlank_ShouldReturnBadRequest()
        {
            // Act
            var result = await _podcastSearchService.SearchPodcasts("   ");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Type something to search for"));
        }

        [Test]
        public async Task SearchPodcasts_WhenSearchIsOff_ShouldReturnBadRequest()
        {
            // Arrange
            var service = new PodcastSearchService(DbContext, MockFactory.CreatePodcastSearchClient(enabled: false).Object, MockFactory.CreateUserContextHelper(_userId).Object);

            // Act
            var result = await service.SearchPodcasts("kitchen");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Podcast search isn't set up. Add a podcast by its feed link instead"));
        }
    }
}
