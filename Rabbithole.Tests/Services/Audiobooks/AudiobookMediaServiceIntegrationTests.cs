using Rabbithole.Domain.Helpers.Http;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Audiobooks;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Audiobooks
{
    [TestFixture]
    public class AudiobookMediaServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private TestAudioFolder _folder = null!;
        private AudiobookMediaService _audiobookMediaService = null!;

        protected override Task CustomSetUp()
        {
            _folder = new TestAudioFolder();
            _audiobookMediaService = new AudiobookMediaService(DbContext, MockFactory.CreateAudiobookPathHelper(_folder.Root), new LocalFileStreamer());
            return Task.CompletedTask;
        }

        [TearDown]
        public void DisposeAudioFolder()
        {
            _folder.Dispose();
        }

        [Test]
        public async Task StreamPart_ShouldStreamTheFileFromTheFolder()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext, "Book", "Author", fileDurations: [600]);
            var file = book.Files.Single();
            _folder.WriteFile(file.RelativePath, Enumerable.Range(0, 100).Select(x => (byte)x).ToArray());

            // Act
            var result = await _audiobookMediaService.StreamPart(file.Id, "bytes=10-19");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(result.Value.IsPartial, Is.True);
            Assert.That(result.Value.ContentRange, Is.EqualTo("bytes 10-19/100"));
            using var copy = new MemoryStream();
            await result.Value.Content.CopyToAsync(copy);
            await result.Value.Content.DisposeAsync();
            Assert.That(copy.ToArray(), Is.EqualTo(Enumerable.Range(10, 10).Select(x => (byte)x).ToArray()));
        }

        [Test]
        public async Task StreamPart_WhenTheFileHasGone_ShouldReturnNotFound()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext);

            // Act
            var result = await _audiobookMediaService.StreamPart(book.Files.Single().Id, null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("This audiobook's file has gone. Scan the audiobooks folder again"));
        }

        [Test]
        public async Task StreamPart_WhenAudiobooksAreNoLongerSetUp_ShouldReturnNotFound()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext);
            _folder.WriteFile(book.Files.Single().RelativePath, [1, 2, 3]);
            var service = new AudiobookMediaService(DbContext, MockFactory.CreateAudiobookPathHelper(null), new LocalFileStreamer());

            // Act
            var result = await service.StreamPart(book.Files.Single().Id, null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("This audiobook's file has gone. Scan the audiobooks folder again"));
        }

        [Test]
        public async Task StreamPart_WhenPartMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _audiobookMediaService.StreamPart(999, null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Audiobook not found"));
        }

        [TestCase(64, 1)]
        [TestCase(160, 1)]
        [TestCase(300, 6)]
        [TestCase(2000, 6)]
        public async Task GetCover_ShouldReturnTheSmallestStoredSizeThatIsBigEnough(int size, byte expected)
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext);
            await TestDatabaseSeedHelper.SeedAudiobookCover(DbContext, book.Id, 160, [1]);
            await TestDatabaseSeedHelper.SeedAudiobookCover(DbContext, book.Id, 600, [6]);

            // Act
            var result = await _audiobookMediaService.GetCover(book.Id, size);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("image/jpeg"));
            Assert.That(((MemoryStream)result.Value.Content).ToArray(), Is.EqualTo(new[] { expected }));
        }

        [Test]
        public async Task GetCover_WhenTheBookHasNoCover_ShouldReturnNotFound()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext);

            // Act
            var result = await _audiobookMediaService.GetCover(book.Id, 300);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Cover art not found"));
        }
    }
}
