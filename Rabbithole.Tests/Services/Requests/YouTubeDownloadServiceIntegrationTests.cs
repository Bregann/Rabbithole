using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.YouTube;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.YouTube;
using Rabbithole.Domain.Services.Requests;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Requests
{
    [TestFixture]
    public class YouTubeDownloadServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<IYtDlpClient> _ytDlpClient = null!;
        private Mock<ILibraryScanHelper> _libraryScanHelper = null!;
        private YouTubeDownloadService _service = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _ytDlpClient = MockFactory.CreateYtDlpClient();
            _libraryScanHelper = new Mock<ILibraryScanHelper>();
            _libraryScanHelper.Setup(x => x.ScanForNewFiles(It.IsAny<int>())).ReturnsAsync(true);
            _service = new YouTubeDownloadService(DbContext, _ytDlpClient.Object, _libraryScanHelper.Object, TimeProvider.System);
        }

        private void SetUpDownload(YtDlpDownloadResult result, params double[] progress) =>
            _ytDlpClient
                .Setup(x => x.Download(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<Action<double>>()))
                .Callback((string _, int _, Action<double> onProgress) =>
                {
                    foreach (var value in progress)
                    {
                        onProgress(value);
                    }
                })
                .ReturnsAsync(result);

        private async Task<YouTubeDownload> Reload(int id)
        {
            DbContext.ChangeTracker.Clear();
            return await DbContext.YouTubeDownloads.SingleAsync(x => x.Id == id);
        }

        [Test]
        public async Task RunDownload_WhenEverythingIsSaved_ShouldMarkItDone()
        {
            // Arrange
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId, itemCount: 3);
            SetUpDownload(new YtDlpDownloadResult { SavedCount = 3 }, 0.5, 1);

            // Act
            await _service.RunDownload(download.Id);

            // Assert
            var saved = await Reload(download.Id);
            Assert.That(saved.Status, Is.EqualTo(YouTubeDownloadStatus.Done));
            Assert.That(saved.Progress, Is.EqualTo(1));
            Assert.That(saved.Message, Is.Null);
            Assert.That(saved.FinishedAt, Is.Not.Null);
            _ytDlpClient.Verify(x => x.Download(download.Url, 3, It.IsAny<Action<double>>()), Times.Once);
        }

        [Test]
        public async Task RunDownload_WhenTheLinkHasNotBeenRead_ShouldReadItSaveItsDetailsThenDownload()
        {
            // Arrange
            const string url = "https://music.youtube.com/playlist?list=OLAK5uy_abc";
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId, url, itemCount: 0, title: url);
            _ytDlpClient.Setup(x => x.GetInfo(url)).ReturnsAsync(new YtDlpInfo
            {
                Type = "playlist",
                Id = "OLAK5uy_abc",
                Title = "Late Night Sessions",
                Channel = "Kestrel & Vine - Topic",
                PlaylistCount = 140,
                Thumbnails = [new YtDlpThumbnail { Url = "https://i.ytimg.com/small.jpg" }, new YtDlpThumbnail { Url = "https://i.ytimg.com/large.jpg" }]
            });
            SetUpDownload(new YtDlpDownloadResult { SavedCount = 100 });

            // Act
            await _service.RunDownload(download.Id);

            // Assert
            var saved = await Reload(download.Id);
            Assert.That(saved.Title, Is.EqualTo("Late Night Sessions"));
            Assert.That(saved.Channel, Is.EqualTo("Kestrel & Vine"));
            Assert.That(saved.ThumbnailUrl, Is.EqualTo("https://i.ytimg.com/large.jpg"));
            Assert.That(saved.ItemCount, Is.EqualTo(YouTubeRequestService.MaxPlaylistItems));
            Assert.That(saved.Status, Is.EqualTo(YouTubeDownloadStatus.Done));
            _ytDlpClient.Verify(x => x.Download(url, YouTubeRequestService.MaxPlaylistItems, It.IsAny<Action<double>>()), Times.Once);
        }

        [Test]
        public async Task RunDownload_WhenTheLinkWasAlreadyRead_ShouldNotReadItAgain()
        {
            // Arrange
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId, itemCount: 1);
            SetUpDownload(new YtDlpDownloadResult { SavedCount = 1 });

            // Act
            await _service.RunDownload(download.Id);

            // Assert
            _ytDlpClient.Verify(x => x.GetInfo(It.IsAny<string>()), Times.Never);
            Assert.That((await Reload(download.Id)).Title, Is.EqualTo("Harbour Lights"));
        }

        [Test]
        public async Task RunDownload_WhenThereIsNothingAtTheLink_ShouldMarkItFailedWithoutDownloading()
        {
            // Arrange
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId, itemCount: 0);
            _ytDlpClient.Setup(x => x.GetInfo(download.Url)).ReturnsAsync((YtDlpInfo?)null);

            // Act
            await _service.RunDownload(download.Id);

            // Assert
            var saved = await Reload(download.Id);
            Assert.That(saved.Status, Is.EqualTo(YouTubeDownloadStatus.Failed));
            Assert.That(saved.Message, Is.EqualTo("Couldn't find anything to download at that link"));
            Assert.That(saved.FinishedAt, Is.Not.Null);
            _ytDlpClient.Verify(x => x.Download(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<Action<double>>()), Times.Never);
        }

        [Test]
        public async Task RunDownload_ForAnEmptyPlaylist_ShouldMarkItFailed()
        {
            // Arrange
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId, itemCount: 0);
            _ytDlpClient.Setup(x => x.GetInfo(download.Url)).ReturnsAsync(new YtDlpInfo { Type = "playlist", Id = "empty", PlaylistCount = 0 });

            // Act
            await _service.RunDownload(download.Id);

            // Assert
            var saved = await Reload(download.Id);
            Assert.That(saved.Status, Is.EqualTo(YouTubeDownloadStatus.Failed));
            Assert.That(saved.Message, Is.EqualTo("Couldn't find anything to download at that link"));
        }

        [Test]
        public async Task RunDownload_WhenTheFolderCantBeWritten_ShouldFailWithTheReasonBeforeReadingTheLink()
        {
            // Arrange
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId, itemCount: 0);
            _ytDlpClient.Setup(x => x.CheckDownloadFolder()).Throws(new ExternalServiceException("Rabbithole can't save into the YouTube folder (/youtube)"));

            // Act
            await _service.RunDownload(download.Id);

            // Assert
            var saved = await Reload(download.Id);
            Assert.That(saved.Status, Is.EqualTo(YouTubeDownloadStatus.Failed));
            Assert.That(saved.Message, Is.EqualTo("Rabbithole can't save into the YouTube folder (/youtube)"));
            _ytDlpClient.Verify(x => x.GetInfo(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task RunDownload_WhenSomeOfAPlaylistFails_ShouldSayHowManyWereSaved()
        {
            // Arrange
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId, itemCount: 3);
            SetUpDownload(new YtDlpDownloadResult { SavedCount = 2, Error = "Video unavailable" });

            // Act
            await _service.RunDownload(download.Id);

            // Assert
            var saved = await Reload(download.Id);
            Assert.That(saved.Status, Is.EqualTo(YouTubeDownloadStatus.Done));
            Assert.That(saved.Message, Is.EqualTo("Saved 2 of 3. Video unavailable"));
        }

        [Test]
        public async Task RunDownload_WhenNothingIsSaved_ShouldMarkItFailedWithYtDlpsError()
        {
            // Arrange
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId);
            SetUpDownload(new YtDlpDownloadResult { SavedCount = 0, Error = "Video unavailable" });

            // Act
            await _service.RunDownload(download.Id);

            // Assert
            var saved = await Reload(download.Id);
            Assert.That(saved.Status, Is.EqualTo(YouTubeDownloadStatus.Failed));
            Assert.That(saved.Message, Is.EqualTo("Video unavailable"));
            Assert.That(saved.Progress, Is.Null);
            Assert.That(saved.FinishedAt, Is.Not.Null);
            _libraryScanHelper.Verify(x => x.ScanForNewFiles(It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task RunDownload_WhenYtDlpCantRun_ShouldMarkItFailedWithTheReason()
        {
            // Arrange
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId);
            _ytDlpClient
                .Setup(x => x.Download(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<Action<double>>()))
                .ThrowsAsync(new ExternalServiceException("The YouTube download folder (/youtube) isn't there. Check it's mounted into the container"));

            // Act
            await _service.RunDownload(download.Id);

            // Assert
            var saved = await Reload(download.Id);
            Assert.That(saved.Status, Is.EqualTo(YouTubeDownloadStatus.Failed));
            Assert.That(saved.Message, Does.StartWith("The YouTube download folder"));
        }

        [Test]
        public async Task RunDownload_WhenSomethingUnexpectedBreaks_ShouldMarkItFailedWithoutTheDetails()
        {
            // Arrange
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId);
            _ytDlpClient
                .Setup(x => x.Download(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<Action<double>>()))
                .ThrowsAsync(new InvalidOperationException("internal detail"));

            // Act
            await _service.RunDownload(download.Id);

            // Assert
            var saved = await Reload(download.Id);
            Assert.That(saved.Status, Is.EqualTo(YouTubeDownloadStatus.Failed));
            Assert.That(saved.Message, Is.EqualTo("Something went wrong saving it"));
        }

        [Test]
        public async Task RunDownload_ShouldOnlyBeDoneOnceNavidromeHasScanned()
        {
            // Arrange
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId);
            SetUpDownload(new YtDlpDownloadResult { SavedCount = 1 });
            YouTubeDownload? duringScan = null;
            _libraryScanHelper
                .Setup(x => x.ScanForNewFiles(_userId))
                .Returns(async () =>
                {
                    duringScan = await Reload(download.Id);
                    return true;
                });

            // Act
            await _service.RunDownload(download.Id);

            // Assert
            Assert.That(duringScan!.Status, Is.EqualTo(YouTubeDownloadStatus.Downloading));
            Assert.That(duringScan.Progress, Is.EqualTo(1));
            Assert.That((await Reload(download.Id)).Status, Is.EqualTo(YouTubeDownloadStatus.Done));
        }

        [Test]
        public async Task RunDownload_WhenNoScanFinishes_ShouldBeDoneAndSayItComesLater()
        {
            // Arrange
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId, itemCount: 3);
            SetUpDownload(new YtDlpDownloadResult { SavedCount = 2, Error = "Video unavailable." });
            _libraryScanHelper.Setup(x => x.ScanForNewFiles(_userId)).ReturnsAsync(false);

            // Act
            await _service.RunDownload(download.Id);

            // Assert
            var saved = await Reload(download.Id);
            Assert.That(saved.Status, Is.EqualTo(YouTubeDownloadStatus.Done));
            Assert.That(saved.Message, Is.EqualTo("Saved 2 of 3. Video unavailable. It'll be in your library after Navidrome's next scan"));
        }

        [Test]
        public async Task RunDownload_WhenNavidromeCantBeReached_ShouldStillBeDone()
        {
            // Arrange
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId);
            SetUpDownload(new YtDlpDownloadResult { SavedCount = 1 });
            _libraryScanHelper.Setup(x => x.ScanForNewFiles(_userId)).ThrowsAsync(new ExternalServiceException("Couldn't reach Navidrome"));

            // Act
            await _service.RunDownload(download.Id);

            // Assert
            var saved = await Reload(download.Id);
            Assert.That(saved.Status, Is.EqualTo(YouTubeDownloadStatus.Done));
            Assert.That(saved.Message, Is.EqualTo("It'll be in your library after Navidrome's next scan"));
        }

        [Test]
        public async Task RunDownload_WhenTheServerStoppedDuringTheScan_ShouldScanWithoutDownloadingAgain()
        {
            // Arrange
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId, status: YouTubeDownloadStatus.Downloading);
            await DbContext.YouTubeDownloads
                .Where(x => x.Id == download.Id)
                .ExecuteUpdateAsync(x => x.SetProperty(d => d.FinishedAt, DateTime.UtcNow).SetProperty(d => d.Message, "Saved 2 of 3"));

            // Act
            await _service.RunDownload(download.Id);

            // Assert
            var saved = await Reload(download.Id);
            Assert.That(saved.Status, Is.EqualTo(YouTubeDownloadStatus.Done));
            Assert.That(saved.Message, Is.EqualTo("Saved 2 of 3"));
            _libraryScanHelper.Verify(x => x.ScanForNewFiles(_userId), Times.Once);
            _ytDlpClient.Verify(x => x.Download(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<Action<double>>()), Times.Never);
        }

        [Test]
        public async Task RunDownload_ShouldSaveProgressWhileItRuns()
        {
            // Arrange
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId);
            var finish = new TaskCompletionSource<YtDlpDownloadResult>();
            Action<double>? report = null;
            _ytDlpClient
                .Setup(x => x.Download(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<Action<double>>()))
                .Callback((string _, int _, Action<double> onProgress) => report = onProgress)
                .Returns(finish.Task);

            // Act
            var running = _service.RunDownload(download.Id);

            // The job marks it downloading before it starts yt-dlp
            for (var waited = 0; report == null && waited < 100; waited++)
            {
                await Task.Delay(50);
            }

            report!(0.4);
            await Task.Delay(YouTubeDownloadService.ProgressInterval + TimeSpan.FromMilliseconds(800));

            // Assert: a second context, as the job's is busy
            await using (var other = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(TestContainerSetup.ConnectionString).Options))
            {
                var midway = await other.YouTubeDownloads.SingleAsync(x => x.Id == download.Id);
                Assert.That(midway.Status, Is.EqualTo(YouTubeDownloadStatus.Downloading));
                Assert.That(midway.Progress, Is.EqualTo(0.4));
            }

            finish.SetResult(new YtDlpDownloadResult { SavedCount = 1 });
            await running;
            Assert.That((await Reload(download.Id)).Status, Is.EqualTo(YouTubeDownloadStatus.Done));
        }

        [TestCase(YouTubeDownloadStatus.Done)]
        [TestCase(YouTubeDownloadStatus.Failed)]
        public async Task RunDownload_WhenAlreadyFinished_ShouldDoNothing(YouTubeDownloadStatus status)
        {
            // Arrange
            var download = await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId, status: status);

            // Act
            await _service.RunDownload(download.Id);

            // Assert
            Assert.That((await Reload(download.Id)).Status, Is.EqualTo(status));
            _ytDlpClient.Verify(x => x.Download(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<Action<double>>()), Times.Never);
        }

        [Test]
        public async Task RunDownload_WhenTheDownloadIsGone_ShouldDoNothing()
        {
            // Act
            await _service.RunDownload(999);

            // Assert
            _ytDlpClient.Verify(x => x.Download(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<Action<double>>()), Times.Never);
        }

        [Test]
        public async Task UpdateYtDlp_WhenSetUp_ShouldUpdate()
        {
            // Arrange
            _ytDlpClient.Setup(x => x.Update()).Returns(Task.CompletedTask);

            // Act
            await _service.UpdateYtDlp();

            // Assert
            _ytDlpClient.Verify(x => x.Update(), Times.Once);
        }

        [Test]
        public async Task UpdateYtDlp_WhenNotSetUp_ShouldSkipIt()
        {
            // Arrange
            _ytDlpClient.Setup(x => x.IsConfigured).Returns(false);

            // Act
            await _service.UpdateYtDlp();

            // Assert
            _ytDlpClient.Verify(x => x.Update(), Times.Never);
        }
    }
}
