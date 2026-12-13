using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.DTOs.Audiobooks.Requests;
using Rabbithole.Domain.Helpers.Audiobooks;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Audiobooks;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Audiobooks
{
    /// <summary>Stages real files in a throwaway audiobooks folder: only the folder setting and the user are faked</summary>
    [TestFixture]
    public class AudiobookUploadServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private static readonly DateTime _now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        private int _userId;
        private TestAudioFolder _folder = null!;
        private AudiobookUploadService _audiobookUploadService = null!;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _folder = new TestAudioFolder();
            _audiobookUploadService = CreateService(_folder.Root, _userId);
        }

        [TearDown]
        public void DisposeAudioFolder()
        {
            _folder.Dispose();
        }

        private AudiobookUploadService CreateService(string? rootPath, int userId) => new(
            DbContext,
            MockFactory.CreateUserContextHelper(userId).Object,
            new AudiobookUploadStore(MockFactory.CreateAudiobookPathHelper(rootPath)),
            MockFactory.CreateTimeProvider(_now).Object);

        private static StartAudiobookUploadRequest Request(params (string Name, long Size)[] files) => new()
        {
            Title = "The Lantern Keeper",
            Author = "Ada Wren",
            Files = [.. files.Select(x => new StartAudiobookUploadFileItem { FileName = x.Name, SizeBytes = x.Size })]
        };

        private async Task<Guid> Start(params (string Name, long Size)[] files)
        {
            var result = await _audiobookUploadService.StartUpload(Request(files));
            Assert.That(result.Success, Is.True, result.Error);
            return result.Value.UploadId;
        }

        private string StagingFolder(Guid uploadId) => Path.Combine(_folder.Root, AudiobookUploadStore.StagingFolderName, uploadId.ToString("N"));

        [Test]
        public async Task StartUpload_ShouldRecordTheUploadAndMakeItsStagingFolder()
        {
            // Act
            var result = await _audiobookUploadService.StartUpload(Request(("01 - Arrival.mp3", 100), ("cover.jpg", 10)));

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ChunkSizeBytes, Is.EqualTo(AudiobookUploadService.ChunkSizeBytes));
            var upload = await DbContext.AudiobookUploads.AsNoTracking().Include(x => x.Files).SingleAsync();
            Assert.That(upload.Id, Is.EqualTo(result.Value.UploadId));
            Assert.That(upload.UserId, Is.EqualTo(_userId));
            Assert.That((upload.Title, upload.Author), Is.EqualTo(("The Lantern Keeper", "Ada Wren")));
            Assert.That((upload.CreatedAt, upload.UpdatedAt, upload.CompletedAt), Is.EqualTo((_now, _now, (DateTime?)null)));
            var files = upload.Files.OrderBy(x => x.Index).ToArray();
            Assert.That(files.Select(x => (x.Index, x.FileName, x.SizeBytes, x.ReceivedBytes, x.IsCover)), Is.EqualTo(new[]
            {
                (0, "01 - Arrival.mp3", 100L, 0L, false),
                (1, "cover.jpg", 10L, 0L, true)
            }));
            Assert.That(Directory.Exists(StagingFolder(upload.Id)), Is.True);
        }

        [Test]
        public async Task StartUpload_ShouldMakeTheTitleAndAuthorSafeFolderNames()
        {
            // Arrange
            var request = Request(("01.mp3", 100));
            request.Title = "../The Lantern: Keeper?";
            request.Author = " .Ada/Wren ";

            // Act
            await _audiobookUploadService.StartUpload(request);

            // Assert
            var upload = await DbContext.AudiobookUploads.AsNoTracking().SingleAsync();
            Assert.That((upload.Title, upload.Author), Is.EqualTo(("The Lantern Keeper", "Ada Wren")));
        }

        [Test]
        public async Task StartUpload_WhenAudiobooksArentSetUp_ShouldReturnBadRequest()
        {
            // Act
            var result = await CreateService(null, _userId).StartUpload(Request(("01.mp3", 100)));

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Audiobooks aren't set up. Add the AudiobooksPath setting first"));
        }

        [TestCase("", "Ada Wren")]
        [TestCase("The Lantern Keeper", "   ")]
        [TestCase("..", "Ada Wren")]
        public async Task StartUpload_WithoutATitleOrAuthor_ShouldReturnBadRequest(string title, string author)
        {
            // Arrange
            var request = Request(("01.mp3", 100));
            request.Title = title;
            request.Author = author;

            // Act
            var result = await _audiobookUploadService.StartUpload(request);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Add the book's title and author"));
        }

        private static IEnumerable<TestCaseData> BadFiles()
        {
            yield return new TestCaseData(Array.Empty<(string, long)>(), "Add the book's audio files");
            yield return new TestCaseData(new[] { ("cover.jpg", 10L) }, "Add the book's audio files");
            yield return new TestCaseData(new[] { ("01.mp3", 100L), ("setup.exe", 10L) }, "setup.exe isn't an audio file or a cover image");
            yield return new TestCaseData(new[] { ("notes", 100L) }, "notes isn't an audio file or a cover image");
            yield return new TestCaseData(new[] { ("01.mp3", 0L) }, "01.mp3 is empty");
            yield return new TestCaseData(new[] { ("01.m4b", AudiobookUploadService.MaxAudioFileBytes + 1) }, "01.m4b is too big");
            yield return new TestCaseData(new[] { ("01.mp3", 100L), ("cover.jpg", AudiobookUploadService.MaxCoverBytes + 1) }, "cover.jpg is too big");
            yield return new TestCaseData(new[] { ("01.mp3", 100L), ("cover.jpg", 10L), ("back.png", 10L) }, "Add at most one cover image");
            yield return new TestCaseData(new[] { ("01.mp3", 100L), ("01.MP3", 100L) }, "Two files have the same name");
            yield return new TestCaseData(
                Enumerable.Range(1, 6).Select(i => ($"{i}.m4b", AudiobookUploadService.MaxAudioFileBytes)).ToArray(),
                "That book is too big to upload");
            yield return new TestCaseData(
                Enumerable.Range(1, AudiobookUploadService.MaxFiles + 1).Select(i => ($"{i}.mp3", 10L)).ToArray(),
                $"A book can have at most {AudiobookUploadService.MaxFiles} files");
        }

        [TestCaseSource(nameof(BadFiles))]
        public async Task StartUpload_WithFilesThatWontDo_ShouldReturnBadRequest((string, long)[] files, string error)
        {
            // Act
            var result = await _audiobookUploadService.StartUpload(Request(files));

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo(error));
            Assert.That(await DbContext.AudiobookUploads.AnyAsync(), Is.False);
        }

        [Test]
        public async Task StartUpload_WhenTheBookIsAlreadyInTheLibrary_ShouldReturnConflict()
        {
            // Arrange
            _folder.WriteAudio("Ada Wren/The Lantern Keeper/01.wav");

            // Act
            var result = await _audiobookUploadService.StartUpload(Request(("01.mp3", 100)));

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Conflict));
            Assert.That(result.Error, Is.EqualTo("There's already a book called The Lantern Keeper by Ada Wren"));
        }

        [Test]
        public async Task StartUpload_WithTooManyUploadsInProgress_ShouldReturnBadRequest()
        {
            // Arrange
            for (var i = 0; i < AudiobookUploadService.MaxUploadsInProgress; i++)
            {
                var request = Request(("01.mp3", 100));
                request.Title = $"Book {i}";
                await _audiobookUploadService.StartUpload(request);
            }

            // Act
            var result = await _audiobookUploadService.StartUpload(Request(("01.mp3", 100)));

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Finish or cancel your other uploads first"));
        }

        [Test]
        public async Task UploadChunk_ShouldWriteTheChunksInOrder()
        {
            // Arrange
            var uploadId = await Start(("01.mp3", 6));

            // Act
            var first = await _audiobookUploadService.UploadChunk(new UploadAudiobookChunkRequest { UploadId = uploadId, FileIndex = 0, Offset = 0 }, new MemoryStream([1, 2, 3, 4]));
            var second = await _audiobookUploadService.UploadChunk(new UploadAudiobookChunkRequest { UploadId = uploadId, FileIndex = 0, Offset = 4 }, new MemoryStream([5, 6]));

            // Assert
            Assert.That(first.Value.ReceivedBytes, Is.EqualTo(4));
            Assert.That(second.Value.ReceivedBytes, Is.EqualTo(6));
            Assert.That(File.ReadAllBytes(Path.Combine(StagingFolder(uploadId), "0.mp3")), Is.EqualTo(new byte[] { 1, 2, 3, 4, 5, 6 }));
            Assert.That((await DbContext.AudiobookUploadFiles.AsNoTracking().SingleAsync()).ReceivedBytes, Is.EqualTo(6));
        }

        [TestCase(0)]
        [TestCase(5)]
        public async Task UploadChunk_AtTheWrongOffset_ShouldReturnConflict(long offset)
        {
            // Arrange
            var uploadId = await Start(("01.mp3", 6));
            await _audiobookUploadService.UploadChunk(new UploadAudiobookChunkRequest { UploadId = uploadId, FileIndex = 0, Offset = 0 }, new MemoryStream([1, 2, 3]));

            // Act
            var result = await _audiobookUploadService.UploadChunk(new UploadAudiobookChunkRequest { UploadId = uploadId, FileIndex = 0, Offset = offset }, new MemoryStream([9]));

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Conflict));
            Assert.That(result.Error, Is.EqualTo("Expected the chunk starting at 3"));
        }

        [Test]
        public async Task UploadChunk_PastTheEndOfTheFile_ShouldReturnBadRequestAndKeepNoneOfIt()
        {
            // Arrange
            var uploadId = await Start(("01.mp3", 4));
            await _audiobookUploadService.UploadChunk(new UploadAudiobookChunkRequest { UploadId = uploadId, FileIndex = 0, Offset = 0 }, new MemoryStream([1, 2]));

            // Act
            var result = await _audiobookUploadService.UploadChunk(new UploadAudiobookChunkRequest { UploadId = uploadId, FileIndex = 0, Offset = 2 }, new MemoryStream([3, 4, 5]));

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("That's more than the file's size"));
            Assert.That(File.ReadAllBytes(Path.Combine(StagingFolder(uploadId), "0.mp3")), Is.EqualTo(new byte[] { 1, 2 }));
            Assert.That((await DbContext.AudiobookUploadFiles.AsNoTracking().SingleAsync()).ReceivedBytes, Is.EqualTo(2));
        }

        [Test]
        public async Task UploadChunk_ForSomeoneElsesUpload_ShouldReturnNotFound()
        {
            // Arrange
            var uploadId = await Start(("01.mp3", 4));
            var otherUserId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext, "otheruser")).Id;

            // Act
            var result = await CreateService(_folder.Root, otherUserId)
                .UploadChunk(new UploadAudiobookChunkRequest { UploadId = uploadId, FileIndex = 0, Offset = 0 }, new MemoryStream([1]));

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Upload not found"));
        }

        [Test]
        public async Task UploadChunk_ForAFileNotInTheUpload_ShouldReturnNotFound()
        {
            // Arrange
            var uploadId = await Start(("01.mp3", 4));

            // Act
            var result = await _audiobookUploadService.UploadChunk(new UploadAudiobookChunkRequest { UploadId = uploadId, FileIndex = 3, Offset = 0 }, new MemoryStream([1]));

            // Assert
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
        }

        [Test]
        public async Task GetUpload_ShouldSayHowMuchOfEachFileHasArrived()
        {
            // Arrange
            var uploadId = await Start(("01.mp3", 4), ("02.mp3", 8));
            await _audiobookUploadService.UploadChunk(new UploadAudiobookChunkRequest { UploadId = uploadId, FileIndex = 0, Offset = 0 }, new MemoryStream([1, 2, 3, 4]));

            // Act
            var result = await _audiobookUploadService.GetUpload(uploadId);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Title, Is.EqualTo("The Lantern Keeper"));
            Assert.That(result.Value.Files.Select(x => (x.Index, x.FileName, x.SizeBytes, x.ReceivedBytes)), Is.EqualTo(new[]
            {
                (0, "01.mp3", 4L, 4L),
                (1, "02.mp3", 8L, 0L)
            }));
        }

        [Test]
        public async Task GetUpload_WhenMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _audiobookUploadService.GetUpload(Guid.NewGuid());

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Upload not found"));
        }

        [Test]
        public async Task CancelUpload_ShouldRemoveTheUploadAndItsFiles()
        {
            // Arrange
            var uploadId = await Start(("01.mp3", 4));
            await _audiobookUploadService.UploadChunk(new UploadAudiobookChunkRequest { UploadId = uploadId, FileIndex = 0, Offset = 0 }, new MemoryStream([1, 2]));

            // Act
            var result = await _audiobookUploadService.CancelUpload(new CancelAudiobookUploadRequest { UploadId = uploadId });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(await DbContext.AudiobookUploads.AnyAsync(), Is.False);
            Assert.That(await DbContext.AudiobookUploadFiles.AnyAsync(), Is.False);
            Assert.That(Directory.Exists(StagingFolder(uploadId)), Is.False);
        }

        [Test]
        public async Task CancelUpload_WhenMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _audiobookUploadService.CancelUpload(new CancelAudiobookUploadRequest { UploadId = Guid.NewGuid() });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Upload not found"));
        }
    }
}
