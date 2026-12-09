using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.Helpers.Audiobooks;
using Rabbithole.Domain.Services.Audiobooks;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Audiobooks
{
    [TestFixture]
    public class AudiobookUploadCleanupServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private static readonly DateTime _now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        private int _userId;
        private TestAudioFolder _folder = null!;
        private AudiobookUploadStore _store = null!;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _folder = new TestAudioFolder();
            _store = new AudiobookUploadStore(MockFactory.CreateAudiobookPathHelper(_folder.Root));
        }

        [TearDown]
        public void DisposeAudioFolder()
        {
            _folder.Dispose();
        }

        private async Task<Guid> SeedUpload(string title, DateTime updatedAt, DateTime? completedAt = null)
        {
            var upload = new AudiobookUpload
            {
                Id = Guid.NewGuid(),
                UserId = _userId,
                Title = title,
                Author = "Ada Wren",
                CreatedAt = updatedAt,
                UpdatedAt = updatedAt,
                CompletedAt = completedAt
            };
            DbContext.AudiobookUploads.Add(upload);
            await DbContext.SaveChangesAsync();
            _store.CreateStaging(upload.Id);
            return upload.Id;
        }

        private string StagingFolder(Guid uploadId) => Path.Combine(_folder.Root, AudiobookUploadStore.StagingFolderName, uploadId.ToString("N"));

        [Test]
        public async Task CleanUpAbandonedUploads_ShouldClearUnfinishedUploadsLeftForADay()
        {
            // Arrange
            var abandoned = await SeedUpload("Abandoned", _now.AddDays(-1).AddMinutes(-1));
            var recent = await SeedUpload("Recent", _now.AddHours(-23));
            var completed = await SeedUpload("Completed", _now.AddDays(-30), _now.AddDays(-30));
            var service = new AudiobookUploadCleanupService(DbContext, _store, MockFactory.CreateTimeProvider(_now).Object);

            // Act
            await service.CleanUpAbandonedUploads();

            // Assert
            Assert.That(await DbContext.AudiobookUploads.Select(x => x.Id).OrderBy(x => x).ToArrayAsync(), Is.EqualTo(new[] { recent, completed }.Order().ToArray()));
            Assert.That(Directory.Exists(StagingFolder(abandoned)), Is.False);
            Assert.That(Directory.Exists(StagingFolder(recent)), Is.True);
        }

        [Test]
        public async Task CleanUpAbandonedUploads_WhenAudiobooksArentSetUp_ShouldDoNothing()
        {
            // Arrange
            await SeedUpload("Abandoned", _now.AddDays(-2));
            var service = new AudiobookUploadCleanupService(DbContext, new AudiobookUploadStore(MockFactory.CreateAudiobookPathHelper(null)), MockFactory.CreateTimeProvider(_now).Object);

            // Act
            await service.CleanUpAbandonedUploads();

            // Assert
            Assert.That(await DbContext.AudiobookUploads.CountAsync(), Is.EqualTo(1));
        }
    }
}
