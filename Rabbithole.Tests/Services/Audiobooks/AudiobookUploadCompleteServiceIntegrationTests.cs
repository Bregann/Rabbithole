using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.DTOs.Audiobooks.Requests;
using Rabbithole.Domain.Helpers.Audiobooks;
using Rabbithole.Domain.Helpers.Images;
using Rabbithole.Domain.MockNavidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Audiobooks;
using Rabbithole.Tests.Infrastructure;
using SkiaSharp;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Audiobooks
{
    /// <summary>Uploads real (generated) audio and checks it with the real tag reader, resizer and scan: only the folder setting and user are faked</summary>
    [TestFixture]
    public class AudiobookUploadCompleteServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private static readonly DateTime _now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        private TestAudioFolder _folder = null!;
        private AudiobookUploadService _audiobookUploadService = null!;
        private AudiobookUploadCompleteService _audiobookUploadCompleteService = null!;

        protected override async Task CustomSetUp()
        {
            var userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _folder = new TestAudioFolder();

            var pathHelper = MockFactory.CreateAudiobookPathHelper(_folder.Root);
            var store = new AudiobookUploadStore(pathHelper);
            var userContextHelper = MockFactory.CreateUserContextHelper(userId).Object;
            var timeProvider = MockFactory.CreateTimeProvider(_now).Object;
            var imageResizeHelper = new ImageResizeHelper();
            var tagReader = new AudioTagReader();
            var scanService = new AudiobookScanService(DbContext, pathHelper, new AudiobookFolderScanner(), new AudiobookMetadataReader(tagReader), imageResizeHelper);

            _audiobookUploadService = new AudiobookUploadService(DbContext, userContextHelper, store, timeProvider);
            _audiobookUploadCompleteService = new AudiobookUploadCompleteService(DbContext, userContextHelper, store, new AudiobookUploadVerifier(tagReader, imageResizeHelper), scanService, timeProvider);
        }

        [TearDown]
        public void DisposeAudioFolder()
        {
            _folder.Dispose();
        }

        private static byte[] Jpeg()
        {
            using var surface = SKSurface.Create(new SKImageInfo(40, 40));
            surface.Canvas.Clear(SKColors.Teal);
            using var image = surface.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Jpeg, 80);
            return data.ToArray();
        }

        /// <summary>Starts an upload of the given files and sends all of each</summary>
        private async Task<Guid> Upload(params (string Name, byte[] Content)[] files)
        {
            var start = await _audiobookUploadService.StartUpload(new StartAudiobookUploadRequest
            {
                Title = "The Lantern Keeper",
                Author = "Ada Wren",
                Files = [.. files.Select(x => new StartAudiobookUploadFileItem { FileName = x.Name, SizeBytes = x.Content.Length })]
            });
            Assert.That(start.Success, Is.True, start.Error);

            for (var i = 0; i < files.Length; i++)
            {
                var chunk = await _audiobookUploadService.UploadChunk(
                    new UploadAudiobookChunkRequest { UploadId = start.Value.UploadId, FileIndex = i, Offset = 0 }, new MemoryStream(files[i].Content));
                Assert.That(chunk.Success, Is.True, chunk.Error);
            }

            DbContext.ChangeTracker.Clear();
            return start.Value.UploadId;
        }

        private string StagingFolder(Guid uploadId) => Path.Combine(_folder.Root, AudiobookUploadStore.StagingFolderName, uploadId.ToString("N"));

        [Test]
        public async Task CompleteUpload_ShouldMoveTheBookIntoTheLibraryAndAddIt()
        {
            // Arrange
            var uploadId = await Upload(("01 - Arrival.wav", MockMedia.SongWav("a", 3)), ("02 - The Log.wav", MockMedia.SongWav("b", 2)), ("cover.jpg", Jpeg()));

            // Act
            var result = await _audiobookUploadCompleteService.CompleteUpload(new CompleteAudiobookUploadRequest { UploadId = uploadId });

            // Assert
            Assert.That(result.Success, Is.True, result.Error);
            Assert.That(Directory.GetFiles(_folder.FullPath("Ada Wren/The Lantern Keeper")).Select(Path.GetFileName).Order(),
                Is.EqualTo(new[] { "01 - Arrival.wav", "02 - The Log.wav", "cover.jpg" }));
            Assert.That(Directory.Exists(StagingFolder(uploadId)), Is.False);

            var book = await DbContext.Audiobooks.AsNoTracking().SingleAsync();
            Assert.That(result.Value.AudiobookId, Is.EqualTo(book.Id));
            Assert.That(book.FolderPath, Is.EqualTo("Ada Wren/The Lantern Keeper"));
            Assert.That(await DbContext.AudiobookFiles.CountAsync(), Is.EqualTo(2));
            Assert.That(await DbContext.AudiobookCovers.AnyAsync(), Is.True);

            var upload = await DbContext.AudiobookUploads.AsNoTracking().SingleAsync();
            Assert.That(upload.CompletedAt, Is.EqualTo(_now));
            Assert.That(upload.FolderPath, Is.EqualTo("Ada Wren/The Lantern Keeper"));
        }

        [Test]
        public async Task CompleteUpload_WhenAFileIsStillUploading_ShouldReturnBadRequest()
        {
            // Arrange
            var start = await _audiobookUploadService.StartUpload(new StartAudiobookUploadRequest
            {
                Title = "The Lantern Keeper",
                Author = "Ada Wren",
                Files = [new StartAudiobookUploadFileItem { FileName = "01.wav", SizeBytes = 100 }]
            });

            // Act
            var result = await _audiobookUploadCompleteService.CompleteUpload(new CompleteAudiobookUploadRequest { UploadId = start.Value.UploadId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Not every file has finished uploading"));
            Assert.That(await DbContext.AudiobookUploads.AnyAsync(), Is.True, "The upload is kept so it can carry on");
        }

        [Test]
        public async Task CompleteUpload_WhenAFileIsntAudio_ShouldDiscardTheUpload()
        {
            // Arrange
            var uploadId = await Upload(("01.wav", MockMedia.SongWav("a", 2)), ("02.mp3", "MZ not really an mp3"u8.ToArray()));

            // Act
            var result = await _audiobookUploadCompleteService.CompleteUpload(new CompleteAudiobookUploadRequest { UploadId = uploadId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("02.mp3 isn't audio we can play, so the upload was discarded"));
            Assert.That(await DbContext.AudiobookUploads.AnyAsync(), Is.False);
            Assert.That(Directory.Exists(StagingFolder(uploadId)), Is.False);
            Assert.That(Directory.Exists(_folder.FullPath("Ada Wren")), Is.False);
        }

        [Test]
        public async Task CompleteUpload_WhenTheCoverIsntAnImage_ShouldDiscardTheUpload()
        {
            // Arrange
            var uploadId = await Upload(("01.wav", MockMedia.SongWav("a", 2)), ("cover.jpg", "<html>nope</html>"u8.ToArray()));

            // Act
            var result = await _audiobookUploadCompleteService.CompleteUpload(new CompleteAudiobookUploadRequest { UploadId = uploadId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("cover.jpg isn't an image we can read, so the upload was discarded"));
            Assert.That(await DbContext.AudiobookUploads.AnyAsync(), Is.False);
        }

        [Test]
        public async Task CompleteUpload_WhenTheBookWasAddedMeanwhile_ShouldReturnConflictAndLeaveItAlone()
        {
            // Arrange
            var uploadId = await Upload(("01.wav", MockMedia.SongWav("a", 2)));
            var existing = _folder.WriteAudio("Ada Wren/The Lantern Keeper/already here.wav");

            // Act
            var result = await _audiobookUploadCompleteService.CompleteUpload(new CompleteAudiobookUploadRequest { UploadId = uploadId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Conflict));
            Assert.That(result.Error, Is.EqualTo("There's already a book called The Lantern Keeper by Ada Wren"));
            Assert.That(Directory.GetFiles(Path.GetDirectoryName(existing)!), Is.EqualTo(new[] { existing }));
            Assert.That(Directory.Exists(StagingFolder(uploadId)), Is.False);
        }

        [Test]
        public async Task CompleteUpload_WhenMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _audiobookUploadCompleteService.CompleteUpload(new CompleteAudiobookUploadRequest { UploadId = Guid.NewGuid() });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Upload not found"));
        }

        [Test]
        public async Task CompleteUpload_WhenAlreadyCompleted_ShouldReturnNotFound()
        {
            // Arrange
            var uploadId = await Upload(("01.wav", MockMedia.SongWav("a", 2)));
            await _audiobookUploadCompleteService.CompleteUpload(new CompleteAudiobookUploadRequest { UploadId = uploadId });

            // Act
            var result = await _audiobookUploadCompleteService.CompleteUpload(new CompleteAudiobookUploadRequest { UploadId = uploadId });

            // Assert
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
        }
    }
}
