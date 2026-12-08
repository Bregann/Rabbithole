using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Moq;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Api.Audiobooks;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Audiobooks;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Audiobooks
{
    [TestFixture]
    public class AudiobookBrowseServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private static readonly DateTime _now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        private int _userId;
        private Mock<IBackgroundJobClient> _backgroundJobClient = null!;
        private AudiobookBrowseService _audiobookBrowseService = null!;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _backgroundJobClient = MockFactory.CreateBackgroundJobClient();
            _audiobookBrowseService = CreateService("/audiobooks");
        }

        private AudiobookBrowseService CreateService(string? rootPath) =>
            new(DbContext, MockFactory.CreateUserContextHelper(_userId).Object, MockFactory.CreateAudiobookPathHelper(rootPath), _backgroundJobClient.Object);

        [Test]
        public async Task GetAudiobooks_ShouldListEveryBookByAuthorThenTitle()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedAudiobook(DbContext, "Zebra Days", "Bea Lowe");
            await TestDatabaseSeedHelper.SeedAudiobook(DbContext, "Cold Water", "Ada Wren");
            await TestDatabaseSeedHelper.SeedAudiobook(DbContext, "Apple Season", "Bea Lowe");

            // Act
            var result = await _audiobookBrowseService.GetAudiobooks();

            // Assert
            Assert.That(result.IsEnabled, Is.True);
            Assert.That(result.Audiobooks.Select(x => x.Title), Is.EqualTo(new[] { "Cold Water", "Apple Season", "Zebra Days" }));
            Assert.That(result.InProgress, Is.Empty);
        }

        [Test]
        public async Task GetAudiobooks_ShouldShowTheUsersProgressAndCovers()
        {
            // Arrange
            var started = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, "Started", fileDurations: [600, 400]);
            var finished = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, "Finished", fileDurations: [300, 300]);
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, _userId, started.Id, 1, 50, false, _now);
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, _userId, finished.Id, 0, 0, true, _now);
            await TestDatabaseSeedHelper.SeedAudiobookCover(DbContext, started.Id, 160, [1]);

            // Act
            var result = await _audiobookBrowseService.GetAudiobooks();

            // Assert
            var startedItem = result.Audiobooks.Single(x => x.Id == started.Id);
            Assert.That(startedItem.ListenedSeconds, Is.EqualTo(650));
            Assert.That(startedItem.DurationSeconds, Is.EqualTo(1000));
            Assert.That(startedItem.IsFinished, Is.False);
            Assert.That(startedItem.CoverArtId, Is.EqualTo($"audiobook-{started.Id}"));
            var finishedItem = result.Audiobooks.Single(x => x.Id == finished.Id);
            Assert.That(finishedItem.ListenedSeconds, Is.EqualTo(600));
            Assert.That(finishedItem.IsFinished, Is.True);
            Assert.That(finishedItem.CoverArtId, Is.Null);
        }

        [Test]
        public async Task GetAudiobooks_ShouldListBooksInProgressMostRecentFirst()
        {
            // Arrange
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            var older = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, "Older");
            var newer = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, "Newer");
            var finished = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, "Finished");
            var notStarted = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, "Not started");
            var othersBook = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, "Someone else's");
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, _userId, older.Id, 0, 100, false, _now.AddDays(-2));
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, _userId, newer.Id, 0, 100, false, _now.AddDays(-1));
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, _userId, finished.Id, 0, 0, true, _now);
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, _userId, notStarted.Id, 0, 0, false, _now);
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, other.Id, othersBook.Id, 0, 100, false, _now);

            // Act
            var result = await _audiobookBrowseService.GetAudiobooks();

            // Assert
            Assert.That(result.InProgress.Select(x => x.Title), Is.EqualTo(new[] { "Newer", "Older" }));
        }

        [Test]
        public async Task GetAudiobooks_WhenNotSetUp_ShouldSaySo()
        {
            // Arrange
            var service = CreateService(null);

            // Act
            var result = await service.GetAudiobooks();

            // Assert
            Assert.That(result.IsEnabled, Is.False);
            Assert.That(result.Audiobooks, Is.Empty);
        }

        [Test]
        public async Task GetAudiobook_ShouldReturnItsPartsAndChapters()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, "The Lantern Keeper", "Ada Wren", fileDurations: [600, 400]);
            await TestDatabaseSeedHelper.SeedAudiobookChapter(DbContext, book.Id, 0, "Arrival", 0, 0, 300.4);
            await TestDatabaseSeedHelper.SeedAudiobookChapter(DbContext, book.Id, 1, "The Log", 0, 300.4, 299.6);
            await TestDatabaseSeedHelper.SeedAudiobookChapter(DbContext, book.Id, 2, "Morning", 1, 0, 400);
            await TestDatabaseSeedHelper.SeedAudiobookCover(DbContext, book.Id, 600, [1]);
            var files = book.Files.OrderBy(x => x.Index).ToArray();

            // Act
            var result = await _audiobookBrowseService.GetAudiobook(book.Id);

            // Assert
            Assert.That(result.Success, Is.True);
            var dto = result.Value;
            Assert.That(dto.Title, Is.EqualTo("The Lantern Keeper"));
            Assert.That(dto.Author, Is.EqualTo("Ada Wren"));
            Assert.That(dto.DurationSeconds, Is.EqualTo(1000));
            Assert.That(dto.ResumePartId, Is.Null);
            Assert.That(dto.Parts.Select(x => x.Id), Is.EqualTo(new[] { $"bookpart-{files[0].Id}", $"bookpart-{files[1].Id}" }));
            Assert.That(dto.Parts.All(x => x.Kind == MediaKind.AudiobookPart && x.AudiobookId == book.Id && x.ArtistName == "Ada Wren"), Is.True);
            Assert.That(dto.Parts.Select(x => x.CoverArtId).Distinct(), Is.EqualTo(new[] { $"audiobook-{book.Id}" }));
            Assert.That(dto.Parts.Select(x => x.TrackNumber), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(dto.Chapters.Select(x => x.Title), Is.EqualTo(new[] { "Arrival", "The Log", "Morning" }));
            Assert.That(dto.Chapters.Select(x => x.PartId), Is.EqualTo(new[] { dto.Parts[0].Id, dto.Parts[0].Id, dto.Parts[1].Id }));
            Assert.That(dto.Chapters.Select(x => x.StartSeconds), Is.EqualTo(new[] { 0, 300, 0 }));
            Assert.That(dto.Chapters.Select(x => x.BookStartSeconds), Is.EqualTo(new[] { 0, 300, 600 }));
        }

        [Test]
        public async Task GetAudiobook_WhenStarted_ShouldResumeFromTheSavedPlace()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, fileDurations: [600, 400]);
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, _userId, book.Id, 1, 120, false, _now);

            // Act
            var result = await _audiobookBrowseService.GetAudiobook(book.Id);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ResumePartId, Is.EqualTo(result.Value.Parts[1].Id));
            Assert.That(result.Value.ResumePositionSeconds, Is.EqualTo(120));
            Assert.That(result.Value.ListenedSeconds, Is.EqualTo(720));
        }

        [Test]
        public async Task GetAudiobook_WhenFinished_ShouldStartFromTheBeginning()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, fileDurations: [600, 400]);
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, _userId, book.Id, 0, 0, true, _now);

            // Act
            var result = await _audiobookBrowseService.GetAudiobook(book.Id);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.IsFinished, Is.True);
            Assert.That(result.Value.ResumePartId, Is.Null);
            Assert.That(result.Value.ResumePositionSeconds, Is.EqualTo(0));
            Assert.That(result.Value.ListenedSeconds, Is.EqualTo(1000));
        }

        [Test]
        public async Task GetAudiobook_WithNoAuthor_ShouldNameTheAuthorUnknown()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, author: null);

            // Act
            var result = await _audiobookBrowseService.GetAudiobook(book.Id);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Author, Is.Null);
            Assert.That(result.Value.Parts.Single().ArtistName, Is.EqualTo("Unknown author"));
        }

        [Test]
        public async Task GetAudiobook_WhenMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _audiobookBrowseService.GetAudiobook(999);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Audiobook not found"));
        }

        [Test]
        public void RequestScan_ShouldEnqueueAScan()
        {
            // Act
            var result = _audiobookBrowseService.RequestScan();

            // Assert
            Assert.That(result.Success, Is.True);
            _backgroundJobClient.Verify(x => x.Create(
                It.Is<Job>(job => job.Type == typeof(IAudiobookScanService) && job.Method.Name == nameof(IAudiobookScanService.ScanLibrary)),
                It.IsAny<EnqueuedState>()), Times.Once);
        }

        [Test]
        public void RequestScan_WhenNotSetUp_ShouldFailWithoutEnqueuing()
        {
            // Arrange
            var service = CreateService(null);

            // Act
            var result = service.RequestScan();

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Audiobooks aren't set up. Add the AudiobooksPath setting first"));
            _backgroundJobClient.Verify(x => x.Create(It.IsAny<Job>(), It.IsAny<IState>()), Times.Never);
        }
    }
}
