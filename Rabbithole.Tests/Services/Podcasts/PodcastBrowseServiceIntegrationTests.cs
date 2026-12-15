using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Podcasts;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Podcasts
{
    [TestFixture]
    public class PodcastBrowseServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private static readonly DateTime _day = new(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);

        private int _userId;
        private int _otherUserId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _otherUserId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext, "someoneelse")).Id;
        }

        private PodcastBrowseService CreateService(bool canSearch = true)
        {
            return new PodcastBrowseService(DbContext, MockFactory.CreateUserContextHelper(_userId).Object, MockFactory.CreatePodcastSearchClient(canSearch).Object);
        }

        [Test]
        public async Task GetPodcasts_ShouldListFollowedPodcastsNewestFirstWithUnplayedCounts()
        {
            // Arrange
            var older = await TestDatabaseSeedHelper.SeedPodcast(DbContext, "Older", "https://feeds.example.com/older.xml");
            var newer = await TestDatabaseSeedHelper.SeedPodcast(DbContext, "Newer", "https://feeds.example.com/newer.xml");
            var notFollowed = await TestDatabaseSeedHelper.SeedPodcast(DbContext, "Not followed", "https://feeds.example.com/other.xml");
            var played = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, older.Id, "o-1", _day);
            await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, older.Id, "o-2", _day.AddDays(1));
            await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, newer.Id, "n-1", _day.AddDays(5));
            await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, notFollowed.Id, "x-1", _day.AddDays(9));
            await TestDatabaseSeedHelper.SeedPodcastImage(DbContext, newer.Id, 160, [1]);
            await TestDatabaseSeedHelper.SeedPodcastSubscription(DbContext, _userId, older.Id);
            await TestDatabaseSeedHelper.SeedPodcastSubscription(DbContext, _userId, newer.Id);
            await TestDatabaseSeedHelper.SeedPodcastSubscription(DbContext, _otherUserId, notFollowed.Id);
            await TestDatabaseSeedHelper.SeedEpisodeProgress(DbContext, _userId, played.Id, 0, true, _day);

            // Act
            var result = await CreateService().GetPodcasts();

            // Assert
            Assert.That(result.CanSearch, Is.True);
            Assert.That(result.Podcasts.Select(x => x.Title), Is.EqualTo(new[] { "Newer", "Older" }));
            Assert.That(result.Podcasts[0].CoverArtId, Is.EqualTo($"podcast-{newer.Id}"));
            Assert.That(result.Podcasts[0].UnplayedCount, Is.EqualTo(1));
            Assert.That(result.Podcasts[0].LatestEpisodeAt, Is.EqualTo(_day.AddDays(5)));
            Assert.That(result.Podcasts[1].CoverArtId, Is.Null);
            Assert.That(result.Podcasts[1].UnplayedCount, Is.EqualTo(1));
        }

        [Test]
        public async Task GetPodcasts_ShouldPutStartedEpisodesInProgressAndNewOnesInLatest()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);
            var started = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "e-1", _day);
            var finished = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "e-2", _day.AddDays(1));
            var fresh = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "e-3", _day.AddDays(2));
            var fresher = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "e-4", _day.AddDays(3));
            await TestDatabaseSeedHelper.SeedPodcastSubscription(DbContext, _userId, podcast.Id);
            await TestDatabaseSeedHelper.SeedEpisodeProgress(DbContext, _userId, started.Id, 420, false, _day.AddDays(4));
            await TestDatabaseSeedHelper.SeedEpisodeProgress(DbContext, _userId, finished.Id, 0, true, _day.AddDays(4));
            // Someone else's progress doesn't count
            await TestDatabaseSeedHelper.SeedEpisodeProgress(DbContext, _otherUserId, fresh.Id, 99, false, _day.AddDays(4));

            // Act
            var result = await CreateService().GetPodcasts();

            // Assert
            Assert.That(result.InProgress.Select(x => x.Id), Is.EqualTo(new[] { $"episode-{started.Id}" }));
            Assert.That(result.InProgress[0].PositionSeconds, Is.EqualTo(420));
            Assert.That(result.InProgress[0].PodcastTitle, Is.EqualTo("Test Podcast"));
            Assert.That(result.Latest.Select(x => x.Id), Is.EqualTo(new[] { $"episode-{fresher.Id}", $"episode-{fresh.Id}" }));
            Assert.That(result.Latest[1].PositionSeconds, Is.EqualTo(0));
        }

        [Test]
        public async Task GetPodcasts_WhenSearchIsOff_ShouldSaySo()
        {
            // Act
            var result = await CreateService(canSearch: false).GetPodcasts();

            // Assert
            Assert.That(result.CanSearch, Is.False);
            Assert.That(result.Podcasts, Is.Empty);
        }

        [Test]
        public async Task GetPodcast_ShouldReturnItsEpisodesNewestFirstWithProgress()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);
            var first = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "e-1", _day, 1200, "Short");
            var second = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "e-2", _day.AddDays(7));
            await TestDatabaseSeedHelper.SeedPodcastSubscription(DbContext, _userId, podcast.Id);
            await TestDatabaseSeedHelper.SeedEpisodeProgress(DbContext, _userId, first.Id, 60, false, _day);

            // Act
            var result = await CreateService().GetPodcast(podcast.Id);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Title, Is.EqualTo("Test Podcast"));
            Assert.That(result.Value.FeedUrl, Is.EqualTo(podcast.FeedUrl));
            Assert.That(result.Value.IsSubscribed, Is.True);
            Assert.That(result.Value.Episodes.Select(x => x.Id), Is.EqualTo(new[] { $"episode-{second.Id}", $"episode-{first.Id}" }));
            Assert.That(result.Value.Episodes[1].PositionSeconds, Is.EqualTo(60));
            Assert.That(result.Value.Episodes[1].DurationSeconds, Is.EqualTo(1200));
            Assert.That(result.Value.Episodes[1].Summary, Is.EqualTo("Short"));
            Assert.That(result.Value.Episodes[1].PublishedAt.Kind, Is.EqualTo(DateTimeKind.Utc));
        }

        [Test]
        public async Task GetPodcast_ShouldReturnSeasonAndEpisodeNumbers()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);
            var episode = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "e-1", _day);
            episode.SeasonNumber = 3;
            episode.EpisodeNumber = 12;
            await DbContext.SaveChangesAsync();

            // Act
            var result = await CreateService().GetPodcast(podcast.Id);

            // Assert
            Assert.That(result.Value.Episodes[0].SeasonNumber, Is.EqualTo(3));
            Assert.That(result.Value.Episodes[0].EpisodeNumber, Is.EqualTo(12));
        }

        [Test]
        public async Task GetPodcast_ShouldShortenLongDescriptionsAtAWord()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);
            await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "e-1", _day, description: string.Join(' ', Enumerable.Repeat("word", 200)));

            // Act
            var result = await CreateService().GetPodcast(podcast.Id);

            // Assert
            var summary = result.Value.Episodes[0].Summary!;
            Assert.That(summary, Does.EndWith("word..."));
            Assert.That(summary.Length, Is.LessThanOrEqualTo(281));
        }

        [Test]
        public async Task GetPodcast_WhenNotFollowed_ShouldSaySo()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);
            await TestDatabaseSeedHelper.SeedPodcastSubscription(DbContext, _otherUserId, podcast.Id);

            // Act
            var result = await CreateService().GetPodcast(podcast.Id);

            // Assert
            Assert.That(result.Value.IsSubscribed, Is.False);
        }

        [Test]
        public async Task GetPodcast_WhenMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await CreateService().GetPodcast(999);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Podcast not found"));
        }
    }
}
