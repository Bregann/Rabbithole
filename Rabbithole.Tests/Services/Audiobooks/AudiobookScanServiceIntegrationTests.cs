using ATL;
using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Helpers.Audiobooks;
using Rabbithole.Domain.Helpers.Images;
using Rabbithole.Domain.Services.Audiobooks;
using Rabbithole.Tests.Infrastructure;
using SkiaSharp;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Audiobooks
{
    /// <summary>Scans real (generated) files with the real scanner, tag reader and resizer: only the folder setting is faked</summary>
    [TestFixture]
    public class AudiobookScanServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private TestAudioFolder _folder = null!;
        private AudiobookScanService _audiobookScanService = null!;

        protected override Task CustomSetUp()
        {
            _folder = new TestAudioFolder();
            _audiobookScanService = CreateService(_folder.Root);
            return Task.CompletedTask;
        }

        [TearDown]
        public void DisposeAudioFolder()
        {
            _folder.Dispose();
        }

        private AudiobookScanService CreateService(string? rootPath) =>
            new(DbContext, MockFactory.CreateAudiobookPathHelper(rootPath), new AudiobookFolderScanner(), new AudiobookMetadataReader(new AudioTagReader()), new ImageResizeHelper());

        /// <summary>The job gets a fresh scope each run, so nothing from an earlier scan is still tracked</summary>
        private async Task ScanInItsOwnScope()
        {
            await _audiobookScanService.ScanLibrary();
            DbContext.ChangeTracker.Clear();
        }

        private static byte[] Jpeg()
        {
            using var surface = SKSurface.Create(new SKImageInfo(40, 40));
            surface.Canvas.Clear(SKColors.Teal);
            using var image = surface.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Jpeg, 80);
            return data.ToArray();
        }

        [Test]
        public async Task ScanLibrary_ShouldAddATaggedBookWithItsPartsChaptersAndCover()
        {
            // Arrange
            var cover = Jpeg();
            string[] titles = ["Arrival", "The Log"];
            for (var i = 0; i < titles.Length; i++)
            {
                _folder.WriteAudio($"Ada Wren/The Lantern Keeper/{i + 1:00} - {titles[i]}.wav", 3 + i, track =>
                {
                    track.Title = titles[i];
                    track.Album = "The Lantern Keeper";
                    track.Artist = "Ada Wren";
                    track.Composer = "Tom Hale";
                    track.Year = 2021;
                    track.Description = "A lighthouse keeper's log.";
                    track.EmbeddedPictures.Add(PictureInfo.fromBinaryData(cover, PictureInfo.PIC_TYPE.Front));
                });
            }

            // Act
            await _audiobookScanService.ScanLibrary();

            // Assert
            var book = await DbContext.Audiobooks.AsNoTracking().Include(x => x.Files).Include(x => x.Chapters).SingleAsync();
            Assert.That(book.FolderPath, Is.EqualTo("Ada Wren/The Lantern Keeper"));
            Assert.That(book.Title, Is.EqualTo("The Lantern Keeper"));
            Assert.That(book.Author, Is.EqualTo("Ada Wren"));
            Assert.That(book.Narrator, Is.EqualTo("Tom Hale"));
            Assert.That(book.Year, Is.EqualTo(2021));
            Assert.That(book.Description, Is.EqualTo("A lighthouse keeper's log."));
            Assert.That(book.DurationSeconds, Is.EqualTo(7));
            Assert.That(book.Files.OrderBy(x => x.Index).Select(x => x.Title), Is.EqualTo(titles));
            Assert.That(book.Files.OrderBy(x => x.Index).Select(x => x.RelativePath), Is.EqualTo(new[]
            {
                "Ada Wren/The Lantern Keeper/01 - Arrival.wav",
                "Ada Wren/The Lantern Keeper/02 - The Log.wav"
            }));
            Assert.That(book.Files.All(x => x.ContentType == "audio/wav"), Is.True);
            Assert.That(book.Chapters.OrderBy(x => x.Index).Select(x => (x.Title, x.FileIndex)), Is.EqualTo(new[] { ("Arrival", 0), ("The Log", 1) }));
            var covers = await DbContext.AudiobookCovers.AsNoTracking().OrderBy(x => x.Size).Select(x => x.Size).ToArrayAsync();
            Assert.That(covers, Is.EqualTo(AudiobookScanService.CoverSizes));
        }

        [Test]
        public async Task ScanLibrary_ForOneFileWithChapterMarks_ShouldStoreEachChapter()
        {
            // Arrange
            _folder.WriteAudio("Juno Grey/Small Hours.wav", 30, track =>
            {
                track.Title = "Small Hours";
                track.Artist = "Juno Grey";
                track.Chapters = [new ChapterInfo(0, "Opening"), new ChapterInfo(10_000, "The Night Bus"), new ChapterInfo(20_000, null)];
            });

            // Act
            await _audiobookScanService.ScanLibrary();

            // Assert
            var book = await DbContext.Audiobooks.AsNoTracking().Include(x => x.Files).Include(x => x.Chapters).SingleAsync();
            Assert.That(book.Title, Is.EqualTo("Small Hours"));
            Assert.That(book.Files, Has.Count.EqualTo(1));
            var chapters = book.Chapters.OrderBy(x => x.Index).ToArray();
            Assert.That(chapters.Select(x => x.Title), Is.EqualTo(new[] { "Opening", "The Night Bus", "Chapter 3" }));
            Assert.That(chapters.Select(x => x.StartSeconds), Is.EqualTo(new[] { 0d, 10d, 20d }));
            Assert.That(chapters.Select(x => x.DurationSeconds), Is.EqualTo(new[] { 10d, 10d, 10d }).Within(0.5));
        }

        [Test]
        public async Task ScanLibrary_ForAnUntaggedBookInDiscFolders_ShouldUseTheFoldersAndTheCoverImage()
        {
            // Arrange
            _folder.WriteAudio("The Tall Pines/Notes from the Hill/CD 2/Track 1.wav");
            _folder.WriteAudio("The Tall Pines/Notes from the Hill/CD 1/Track 2.wav");
            _folder.WriteAudio("The Tall Pines/Notes from the Hill/CD 1/Track 1.wav");
            _folder.WriteFile("The Tall Pines/Notes from the Hill/cover.jpg", Jpeg());

            // Act
            await _audiobookScanService.ScanLibrary();

            // Assert
            var book = await DbContext.Audiobooks.AsNoTracking().Include(x => x.Files).SingleAsync();
            Assert.That(book.Title, Is.EqualTo("Notes from the Hill"));
            Assert.That(book.Author, Is.EqualTo("The Tall Pines"));
            Assert.That(book.Files.OrderBy(x => x.Index).Select(x => x.RelativePath), Is.EqualTo(new[]
            {
                "The Tall Pines/Notes from the Hill/CD 1/Track 1.wav",
                "The Tall Pines/Notes from the Hill/CD 1/Track 2.wav",
                "The Tall Pines/Notes from the Hill/CD 2/Track 1.wav"
            }));
            Assert.That(await DbContext.AudiobookCovers.CountAsync(), Is.EqualTo(AudiobookScanService.CoverSizes.Length));
        }

        [Test]
        public async Task ScanLibrary_WhenNothingChanged_ShouldLeaveTheBookAlone()
        {
            // Arrange
            _folder.WriteAudio("Author/Book/01.wav");
            await ScanInItsOwnScope();
            var first = await DbContext.Audiobooks.AsNoTracking().SingleAsync();

            // Act
            await _audiobookScanService.ScanLibrary();

            // Assert
            var second = await DbContext.Audiobooks.AsNoTracking().SingleAsync();
            Assert.That(second.Id, Is.EqualTo(first.Id));
            Assert.That(second.ScannedAt, Is.EqualTo(first.ScannedAt));
        }

        [Test]
        public async Task ScanLibrary_WhenAPartIsAdded_ShouldKeepTheOtherPartsIdsAndTheProgress()
        {
            // Arrange
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _folder.WriteAudio("Author/Book/01.wav", 3);
            _folder.WriteAudio("Author/Book/02.wav", 3);
            await ScanInItsOwnScope();
            var book = await DbContext.Audiobooks.AsNoTracking().Include(x => x.Files).SingleAsync();
            var ids = book.Files.OrderBy(x => x.Index).Select(x => x.Id).ToArray();
            await TestDatabaseSeedHelper.SeedAudiobookProgress(DbContext, user.Id, book.Id, 1, 2, false, DateTime.UtcNow);
            _folder.WriteAudio("Author/Book/03.wav", 3);

            // Act
            await _audiobookScanService.ScanLibrary();

            // Assert
            DbContext.ChangeTracker.Clear();
            var rescanned = await DbContext.Audiobooks.AsNoTracking().Include(x => x.Files).SingleAsync();
            var files = rescanned.Files.OrderBy(x => x.Index).ToArray();
            Assert.That(files, Has.Length.EqualTo(3));
            Assert.That(files.Take(2).Select(x => x.Id), Is.EqualTo(ids));
            Assert.That(rescanned.DurationSeconds, Is.EqualTo(9));
            Assert.That(await DbContext.AudiobookProgress.CountAsync(), Is.EqualTo(1));
        }

        [Test]
        public async Task ScanLibrary_WhenAPartIsRemoved_ShouldDropIt()
        {
            // Arrange
            _folder.WriteAudio("Author/Book/01.wav");
            var second = _folder.WriteAudio("Author/Book/02.wav");
            await ScanInItsOwnScope();
            File.Delete(second);

            // Act
            await _audiobookScanService.ScanLibrary();

            // Assert
            DbContext.ChangeTracker.Clear();
            Assert.That(await DbContext.AudiobookFiles.Select(x => x.RelativePath).ToArrayAsync(), Is.EqualTo(new[] { "Author/Book/01.wav" }));
            Assert.That(await DbContext.AudiobookChapters.CountAsync(), Is.EqualTo(1));
        }

        [Test]
        public async Task ScanLibrary_WhenABookFolderIsRemoved_ShouldRemoveTheBook()
        {
            // Arrange
            _folder.WriteAudio("Author/Kept/01.wav");
            _folder.WriteAudio("Author/Gone/01.wav");
            await ScanInItsOwnScope();
            Directory.Delete(_folder.FullPath("Author/Gone"), true);

            // Act
            await _audiobookScanService.ScanLibrary();

            // Assert
            DbContext.ChangeTracker.Clear();
            Assert.That(await DbContext.Audiobooks.Select(x => x.Title).ToArrayAsync(), Is.EqualTo(new[] { "Kept" }));
            Assert.That(await DbContext.AudiobookFiles.CountAsync(), Is.EqualTo(1));
        }

        [Test]
        public async Task ScanLibrary_WhenTheFolderIsEmpty_ShouldKeepTheKnownBooks()
        {
            // Arrange
            var file = _folder.WriteAudio("Author/Book/01.wav");
            await ScanInItsOwnScope();
            File.Delete(file);

            // Act
            await _audiobookScanService.ScanLibrary();

            // Assert
            Assert.That(await DbContext.Audiobooks.CountAsync(), Is.EqualTo(1));
        }

        [Test]
        public async Task ScanLibrary_WhenTheFolderIsMissing_ShouldKeepTheKnownBooks()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedAudiobook(DbContext);
            var service = CreateService(Path.Combine(_folder.Root, "not-mounted"));

            // Act
            await service.ScanLibrary();

            // Assert
            Assert.That(await DbContext.Audiobooks.CountAsync(), Is.EqualTo(1));
        }

        [Test]
        public async Task ScanLibrary_WhenNotSetUp_ShouldDoNothing()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedAudiobook(DbContext);
            var service = CreateService(null);

            // Act
            await service.ScanLibrary();

            // Assert
            Assert.That(await DbContext.Audiobooks.CountAsync(), Is.EqualTo(1));
        }

        [Test]
        public async Task ScanLibrary_WhenABookHasNothingPlayable_ShouldSkipItAndScanTheRest()
        {
            // Arrange
            _folder.WriteFile("Author/Broken/01.mp3", [1, 2, 3, 4]);
            _folder.WriteAudio("Author/Fine/01.wav");

            // Act
            await _audiobookScanService.ScanLibrary();

            // Assert
            Assert.That(await DbContext.Audiobooks.Select(x => x.Title).ToArrayAsync(), Is.EqualTo(new[] { "Fine" }));
        }
    }
}
