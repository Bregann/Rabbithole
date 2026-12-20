using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.DTOs.Podcasts.Requests;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Podcasts;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Podcasts
{
    [TestFixture]
    public class PodcastProgressServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private static readonly DateTime _now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        private int _userId;
        private int _episodeId;
        private PodcastProgressService _podcastProgressService = null!;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);
            _episodeId = (await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "e-1", _now, 1800)).Id;
            _podcastProgressService = new PodcastProgressService(DbContext, MockFactory.CreateUserContextHelper(_userId).Object, MockFactory.CreateTimeProvider(_now).Object);
        }

        private Task<Domain.Database.Models.PodcastEpisodeProgress> Progress() => DbContext.PodcastEpisodeProgress.AsNoTracking().SingleAsync();

        [Test]
        public async Task SaveEpisodeProgress_ShouldStoreWhereTheUserGotTo()
        {
            // Act
            var result = await _podcastProgressService.SaveEpisodeProgress(new SaveEpisodeProgressRequest { EpisodeId = _episodeId.ToEpisodeMediaId(), PositionSeconds = 300 });

            // Assert
            Assert.That(result.Success, Is.True);
            var progress = await Progress();
            Assert.That(progress.UserId, Is.EqualTo(_userId));
            Assert.That(progress.PositionSeconds, Is.EqualTo(300));
            Assert.That(progress.IsPlayed, Is.False);
            Assert.That(progress.UpdatedAt, Is.EqualTo(_now));
        }

        [Test]
        public async Task SaveEpisodeProgress_WhenSavedBefore_ShouldUpdateIt()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedEpisodeProgress(DbContext, _userId, _episodeId, 100, false, _now.AddDays(-1));

            // Act
            await _podcastProgressService.SaveEpisodeProgress(new SaveEpisodeProgressRequest { EpisodeId = _episodeId.ToEpisodeMediaId(), PositionSeconds = 50 });

            // Assert
            var progress = await Progress();
            Assert.That(progress.PositionSeconds, Is.EqualTo(50));
            Assert.That(progress.UpdatedAt, Is.EqualTo(_now));
        }

        [Test]
        public async Task SaveEpisodeProgress_WhenKeptOfflineAndNewerThanTheSavedPlace_ShouldSaveItAsWhenItWasReached()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedEpisodeProgress(DbContext, _userId, _episodeId, 100, false, _now.AddDays(-1));

            // Act
            var result = await _podcastProgressService.SaveEpisodeProgress(new SaveEpisodeProgressRequest { EpisodeId = _episodeId.ToEpisodeMediaId(), PositionSeconds = 600, ListenedAt = _now.AddHours(-2) });

            // Assert
            Assert.That(result.Success, Is.True);
            var progress = await Progress();
            Assert.That(progress.PositionSeconds, Is.EqualTo(600));
            Assert.That(progress.UpdatedAt, Is.EqualTo(_now.AddHours(-2)));
        }

        [Test]
        public async Task SaveEpisodeProgress_WhenKeptOfflineAndOlderThanTheSavedPlace_ShouldKeepTheSavedPlace()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedEpisodeProgress(DbContext, _userId, _episodeId, 900, false, _now.AddHours(-1));

            // Act
            var result = await _podcastProgressService.SaveEpisodeProgress(new SaveEpisodeProgressRequest { EpisodeId = _episodeId.ToEpisodeMediaId(), PositionSeconds = 600, ListenedAt = _now.AddHours(-2) });

            // Assert
            Assert.That(result.Success, Is.True);
            var progress = await Progress();
            Assert.That(progress.PositionSeconds, Is.EqualTo(900));
            Assert.That(progress.UpdatedAt, Is.EqualTo(_now.AddHours(-1)));
        }

        [TestCase(1770)]
        [TestCase(1800)]
        [TestCase(5000)]
        public async Task SaveEpisodeProgress_NearTheEnd_ShouldMarkItPlayedAndStartItAgainNextTime(int position)
        {
            // Act
            await _podcastProgressService.SaveEpisodeProgress(new SaveEpisodeProgressRequest { EpisodeId = _episodeId.ToEpisodeMediaId(), PositionSeconds = position });

            // Assert
            var progress = await Progress();
            Assert.That(progress.IsPlayed, Is.True);
            Assert.That(progress.PositionSeconds, Is.EqualTo(0));
        }

        [Test]
        public async Task SaveEpisodeProgress_OnAPlayedEpisode_ShouldKeepItPlayed()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedEpisodeProgress(DbContext, _userId, _episodeId, 0, true, _now.AddDays(-1));

            // Act
            await _podcastProgressService.SaveEpisodeProgress(new SaveEpisodeProgressRequest { EpisodeId = _episodeId.ToEpisodeMediaId(), PositionSeconds = 200 });

            // Assert
            var progress = await Progress();
            Assert.That(progress.IsPlayed, Is.True);
            Assert.That(progress.PositionSeconds, Is.EqualTo(200));
        }

        [Test]
        public async Task SaveEpisodeProgress_WithANegativePosition_ShouldStoreZero()
        {
            // Act
            await _podcastProgressService.SaveEpisodeProgress(new SaveEpisodeProgressRequest { EpisodeId = _episodeId.ToEpisodeMediaId(), PositionSeconds = -5 });

            // Assert
            Assert.That((await Progress()).PositionSeconds, Is.EqualTo(0));
        }

        [TestCase("episode-999")]
        [TestCase("s-1")]
        public async Task SaveEpisodeProgress_WhenTheEpisodeIsMissing_ShouldReturnNotFound(string episodeId)
        {
            // Act
            var result = await _podcastProgressService.SaveEpisodeProgress(new SaveEpisodeProgressRequest { EpisodeId = episodeId, PositionSeconds = 10 });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Episode not found"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task SetEpisodePlayed_ShouldMarkItAndStartItFromTheBeginning(bool isPlayed)
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedEpisodeProgress(DbContext, _userId, _episodeId, 900, !isPlayed, _now.AddDays(-1));

            // Act
            var result = await _podcastProgressService.SetEpisodePlayed(new SetEpisodePlayedRequest { EpisodeId = _episodeId.ToEpisodeMediaId(), IsPlayed = isPlayed });

            // Assert
            Assert.That(result.Success, Is.True);
            var progress = await Progress();
            Assert.That(progress.IsPlayed, Is.EqualTo(isPlayed));
            Assert.That(progress.PositionSeconds, Is.EqualTo(0));
        }

        [Test]
        public async Task SetEpisodePlayed_WhenTheEpisodeIsMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _podcastProgressService.SetEpisodePlayed(new SetEpisodePlayedRequest { EpisodeId = "episode-999", IsPlayed = true });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Episode not found"));
        }
    }
}
