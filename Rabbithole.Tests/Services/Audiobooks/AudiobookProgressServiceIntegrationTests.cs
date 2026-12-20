using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.DTOs.Audiobooks.Requests;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Audiobooks;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Audiobooks
{
    [TestFixture]
    public class AudiobookProgressServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private static readonly DateTime _now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        private int _userId;
        private AudiobookProgressService _audiobookProgressService = null!;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _audiobookProgressService = new AudiobookProgressService(DbContext, MockFactory.CreateUserContextHelper(_userId).Object, MockFactory.CreateTimeProvider(_now).Object);
        }

        [Test]
        public async Task SaveProgress_ShouldSaveThePartAndPlaceInIt()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, fileDurations: [600, 600]);
            var part = book.Files.Single(x => x.Index == 1);

            // Act
            var result = await _audiobookProgressService.SaveProgress(new SaveAudiobookProgressRequest { PartId = part.Id.ToAudiobookPartMediaId(), PositionSeconds = 100 });

            // Assert
            Assert.That(result.Success, Is.True);
            var progress = await DbContext.AudiobookProgress.AsNoTracking().SingleAsync();
            Assert.That(progress.UserId, Is.EqualTo(_userId));
            Assert.That(progress.AudiobookId, Is.EqualTo(book.Id));
            Assert.That(progress.FileIndex, Is.EqualTo(1));
            Assert.That(progress.PositionSeconds, Is.EqualTo(100));
            Assert.That(progress.IsFinished, Is.False);
            Assert.That(progress.UpdatedAt, Is.EqualTo(_now));
        }

        [Test]
        public async Task SaveProgress_WhenSavedAgain_ShouldUpdateTheSamePlace()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, fileDurations: [600, 600]);
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, _userId, book.Id, 0, 50, false, _now.AddDays(-1));
            var part = book.Files.Single(x => x.Index == 0);

            // Act
            var result = await _audiobookProgressService.SaveProgress(new SaveAudiobookProgressRequest { PartId = part.Id.ToAudiobookPartMediaId(), PositionSeconds = 300 });

            // Assert
            Assert.That(result.Success, Is.True);
            var progress = await DbContext.AudiobookProgress.AsNoTracking().SingleAsync();
            Assert.That(progress.PositionSeconds, Is.EqualTo(300));
            Assert.That(progress.UpdatedAt, Is.EqualTo(_now));
        }

        [Test]
        public async Task SaveProgress_WhenKeptOfflineAndNewerThanTheSavedPlace_ShouldSaveItAsWhenItWasReached()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, fileDurations: [600, 600]);
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, _userId, book.Id, 0, 50, false, _now.AddDays(-1));
            var part = book.Files.Single(x => x.Index == 1);

            // Act
            var result = await _audiobookProgressService.SaveProgress(new SaveAudiobookProgressRequest { PartId = part.Id.ToAudiobookPartMediaId(), PositionSeconds = 200, ListenedAt = _now.AddHours(-2) });

            // Assert
            Assert.That(result.Success, Is.True);
            var progress = await DbContext.AudiobookProgress.AsNoTracking().SingleAsync();
            Assert.That(progress.FileIndex, Is.EqualTo(1));
            Assert.That(progress.PositionSeconds, Is.EqualTo(200));
            Assert.That(progress.UpdatedAt, Is.EqualTo(_now.AddHours(-2)));
        }

        [Test]
        public async Task SaveProgress_WhenKeptOfflineAndOlderThanTheSavedPlace_ShouldKeepTheSavedPlace()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, fileDurations: [600, 600]);
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, _userId, book.Id, 1, 400, false, _now.AddHours(-1));
            var part = book.Files.Single(x => x.Index == 0);

            // Act
            var result = await _audiobookProgressService.SaveProgress(new SaveAudiobookProgressRequest { PartId = part.Id.ToAudiobookPartMediaId(), PositionSeconds = 100, ListenedAt = _now.AddHours(-2) });

            // Assert
            Assert.That(result.Success, Is.True);
            var progress = await DbContext.AudiobookProgress.AsNoTracking().SingleAsync();
            Assert.That(progress.FileIndex, Is.EqualTo(1));
            Assert.That(progress.PositionSeconds, Is.EqualTo(400));
            Assert.That(progress.UpdatedAt, Is.EqualTo(_now.AddHours(-1)));
        }

        [Test]
        public async Task SaveProgress_WhenKeptOfflineAndNeverStarted_ShouldAddIt()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, fileDurations: [600]);
            var part = book.Files.Single();

            // Act
            var result = await _audiobookProgressService.SaveProgress(new SaveAudiobookProgressRequest { PartId = part.Id.ToAudiobookPartMediaId(), PositionSeconds = 100, ListenedAt = _now.AddHours(-2) });

            // Assert
            Assert.That(result.Success, Is.True);
            var progress = await DbContext.AudiobookProgress.AsNoTracking().SingleAsync();
            Assert.That(progress.PositionSeconds, Is.EqualTo(100));
            Assert.That(progress.UpdatedAt, Is.EqualTo(_now.AddHours(-2)));
        }

        [Test]
        public async Task SaveProgress_WhenNearTheEndOfTheLastPart_ShouldFinishTheBookAndStartItOver()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, fileDurations: [600, 600]);
            var part = book.Files.Single(x => x.Index == 1);

            // Act
            var result = await _audiobookProgressService.SaveProgress(new SaveAudiobookProgressRequest { PartId = part.Id.ToAudiobookPartMediaId(), PositionSeconds = 590 });

            // Assert
            Assert.That(result.Success, Is.True);
            var progress = await DbContext.AudiobookProgress.AsNoTracking().SingleAsync();
            Assert.That(progress.IsFinished, Is.True);
            Assert.That(progress.FileIndex, Is.EqualTo(0));
            Assert.That(progress.PositionSeconds, Is.EqualTo(0));
        }

        [Test]
        public async Task SaveProgress_WhenNearTheEndOfAnEarlierPart_ShouldNotFinishTheBook()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, fileDurations: [600, 600]);
            var part = book.Files.Single(x => x.Index == 0);

            // Act
            var result = await _audiobookProgressService.SaveProgress(new SaveAudiobookProgressRequest { PartId = part.Id.ToAudiobookPartMediaId(), PositionSeconds = 599 });

            // Assert
            Assert.That(result.Success, Is.True);
            var progress = await DbContext.AudiobookProgress.AsNoTracking().SingleAsync();
            Assert.That(progress.IsFinished, Is.False);
            Assert.That(progress.PositionSeconds, Is.EqualTo(599));
        }

        [Test]
        public async Task SaveProgress_WhenTheBookWasFinished_ShouldListenAgainFromTheNewPlace()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, fileDurations: [600]);
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, _userId, book.Id, 0, 0, true, _now.AddDays(-1));

            // Act
            var result = await _audiobookProgressService.SaveProgress(new SaveAudiobookProgressRequest { PartId = book.Files.Single().Id.ToAudiobookPartMediaId(), PositionSeconds = 40 });

            // Assert
            Assert.That(result.Success, Is.True);
            var progress = await DbContext.AudiobookProgress.AsNoTracking().SingleAsync();
            Assert.That(progress.IsFinished, Is.False);
            Assert.That(progress.PositionSeconds, Is.EqualTo(40));
        }

        [Test]
        public async Task SaveProgress_ShouldKeepEachUsersPlaceSeparate()
        {
            // Arrange
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, fileDurations: [600]);
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, other.Id, book.Id, 0, 500, false, _now.AddDays(-1));

            // Act
            await _audiobookProgressService.SaveProgress(new SaveAudiobookProgressRequest { PartId = book.Files.Single().Id.ToAudiobookPartMediaId(), PositionSeconds = 10 });

            // Assert
            var others = await DbContext.AudiobookProgress.AsNoTracking().SingleAsync(x => x.UserId == other.Id);
            Assert.That(others.PositionSeconds, Is.EqualTo(500));
            Assert.That(await DbContext.AudiobookProgress.CountAsync(), Is.EqualTo(2));
        }

        [TestCase("bookpart-999")]
        [TestCase("episode-1")]
        [TestCase("song-1")]
        public async Task SaveProgress_WhenPartMissing_ShouldReturnNotFound(string partId)
        {
            // Act
            var result = await _audiobookProgressService.SaveProgress(new SaveAudiobookProgressRequest { PartId = partId, PositionSeconds = 10 });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Audiobook not found"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task SetFinished_ShouldSetItAndStartTheBookFromTheBeginning(bool isFinished)
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, fileDurations: [600, 600]);
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, _userId, book.Id, 1, 200, !isFinished, _now.AddDays(-1));

            // Act
            var result = await _audiobookProgressService.SetFinished(new SetAudiobookFinishedRequest { AudiobookId = book.Id, IsFinished = isFinished });

            // Assert
            Assert.That(result.Success, Is.True);
            var progress = await DbContext.AudiobookProgress.AsNoTracking().SingleAsync();
            Assert.That(progress.IsFinished, Is.EqualTo(isFinished));
            Assert.That(progress.FileIndex, Is.EqualTo(0));
            Assert.That(progress.PositionSeconds, Is.EqualTo(0));
            Assert.That(progress.UpdatedAt, Is.EqualTo(_now));
        }

        [Test]
        public async Task SetFinished_WhenNeverStarted_ShouldAddTheProgress()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext);

            // Act
            var result = await _audiobookProgressService.SetFinished(new SetAudiobookFinishedRequest { AudiobookId = book.Id, IsFinished = true });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That((await DbContext.AudiobookProgress.AsNoTracking().SingleAsync()).IsFinished, Is.True);
        }

        [Test]
        public async Task SetFinished_WhenBookMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _audiobookProgressService.SetFinished(new SetAudiobookFinishedRequest { AudiobookId = 999, IsFinished = true });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Audiobook not found"));
        }
    }
}
