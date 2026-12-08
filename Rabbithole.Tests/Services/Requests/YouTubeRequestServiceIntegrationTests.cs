using Hangfire.Common;
using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.DTOs.YouTube;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Api.Requests;
using Rabbithole.Domain.Interfaces.Helpers.YouTube;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Requests;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Requests
{
    [TestFixture]
    public class YouTubeRequestServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private const string VideoUrl = "https://www.youtube.com/watch?v=dQw4w9WgXcQ";
        private const string PlaylistUrl = "https://music.youtube.com/playlist?list=OLAK5uy_abc";

        private Mock<IYtDlpClient> _ytDlpClient = null!;
        private List<Job> _jobs = null!;
        private YouTubeRequestService _service = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _ytDlpClient = MockFactory.CreateYtDlpClient();
            _jobs = [];
            _service = CreateService(_userId);
        }

        private YouTubeRequestService CreateService(int userId) => new(
            DbContext,
            _ytDlpClient.Object,
            MockFactory.CreateBackgroundJobClient(_jobs).Object,
            MockFactory.CreateCurrentUserHelper(userId).Object,
            TimeProvider.System);

        private void SetUpVideo(string url = VideoUrl) =>
            _ytDlpClient.Setup(x => x.GetInfo(url)).ReturnsAsync(new YtDlpInfo
            {
                Type = "video",
                Id = "dQw4w9WgXcQ",
                Title = "Harbour Lights (Official Audio)",
                Track = "Harbour Lights",
                Channel = "The Lowlands - Topic",
                Duration = 213.6,
                Thumbnail = "https://i.ytimg.com/vi/dQw4w9WgXcQ/maxresdefault.jpg"
            });

        private void SetUpPlaylist(int count) =>
            _ytDlpClient.Setup(x => x.GetInfo(PlaylistUrl)).ReturnsAsync(new YtDlpInfo
            {
                Type = "playlist",
                Id = "OLAK5uy_abc",
                Title = "Late Night Sessions",
                Channel = "Kestrel & Vine",
                PlaylistCount = count,
                Thumbnails = [new YtDlpThumbnail { Url = "https://i.ytimg.com/small.jpg" }, new YtDlpThumbnail { Url = "https://i.ytimg.com/large.jpg" }],
                Entries = [.. Enumerable.Range(1, count).Select(i => new YtDlpInfo { Id = $"v{i}", Title = $"Song {i}" })]
            });

        [Test]
        public async Task GetInfo_ForAVideo_ShouldDescribeIt()
        {
            // Arrange
            SetUpVideo();

            // Act
            var result = await _service.GetInfo(VideoUrl);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Title, Is.EqualTo("Harbour Lights"));
            Assert.That(result.Value.Channel, Is.EqualTo("The Lowlands"));
            Assert.That(result.Value.DurationSeconds, Is.EqualTo(214));
            Assert.That(result.Value.IsPlaylist, Is.False);
            Assert.That(result.Value.ItemCount, Is.EqualTo(1));
            Assert.That(result.Value.TotalCount, Is.Null);
            Assert.That(result.Value.ThumbnailUrl, Does.EndWith("maxresdefault.jpg"));
        }

        [Test]
        public async Task GetInfo_ForABigPlaylist_ShouldCapHowManyAreSaved()
        {
            // Arrange
            SetUpPlaylist(150);

            // Act
            var result = await _service.GetInfo(PlaylistUrl);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.IsPlaylist, Is.True);
            Assert.That(result.Value.DurationSeconds, Is.Null);
            Assert.That(result.Value.ItemCount, Is.EqualTo(YouTubeRequestService.MaxPlaylistItems));
            Assert.That(result.Value.TotalCount, Is.EqualTo(150));
            Assert.That(result.Value.ThumbnailUrl, Is.EqualTo("https://i.ytimg.com/large.jpg"));
        }

        [Test]
        public async Task GetInfo_WhenNotSetUp_ShouldReturnBadRequest()
        {
            // Arrange
            _ytDlpClient.Setup(x => x.IsConfigured).Returns(false);

            // Act
            var result = await _service.GetInfo(VideoUrl);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("YouTube downloads aren't set up"));
        }

        [TestCase("https://vimeo.com/123")]
        [TestCase("http://192.168.1.20:8686/api/v1/system")]
        [TestCase("not a link")]
        public async Task GetInfo_WhenNotAYouTubeLink_ShouldReturnBadRequestWithoutRunningYtDlp(string url)
        {
            // Act
            var result = await _service.GetInfo(url);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("That isn't a YouTube link"));
            _ytDlpClient.Verify(x => x.GetInfo(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task GetInfo_WhenThereIsNothingThere_ShouldReturnNotFound()
        {
            // Arrange
            _ytDlpClient.Setup(x => x.GetInfo(VideoUrl)).ReturnsAsync((YtDlpInfo?)null);

            // Act
            var result = await _service.GetInfo(VideoUrl);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Couldn't find anything to download at that link"));
        }

        [Test]
        public async Task GetInfo_ForAnEmptyPlaylist_ShouldReturnNotFound()
        {
            // Arrange
            SetUpPlaylist(0);

            // Act
            var result = await _service.GetInfo(PlaylistUrl);

            // Assert
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
        }

        [Test]
        public async System.Threading.Tasks.Task GetInfo_WhenYtDlpFails_ShouldThrowExternalServiceException()
        {
            // Arrange
            _ytDlpClient.Setup(x => x.GetInfo(VideoUrl)).ThrowsAsync(new ExternalServiceException("yt-dlp couldn't read that link"));
            await

                        // Act & Assert
                        Assert.ThrowsAsync<ExternalServiceException>(() => _service.GetInfo(VideoUrl));
        }

        [Test]
        public async Task Download_ShouldSaveTheRequestAndQueueTheJob()
        {
            // Arrange
            SetUpPlaylist(12);

            // Act
            var result = await _service.Download(new() { Url = $"  {PlaylistUrl} " });

            // Assert
            Assert.That(result.Success, Is.True);
            var download = await DbContext.YouTubeDownloads.SingleAsync();
            Assert.That(result.Value.Id, Is.EqualTo(download.Id));
            Assert.That(download.UserId, Is.EqualTo(_userId));
            Assert.That(download.Url, Is.EqualTo(PlaylistUrl));
            Assert.That(download.Title, Is.EqualTo("Late Night Sessions"));
            Assert.That(download.Channel, Is.EqualTo("Kestrel & Vine"));
            Assert.That(download.ItemCount, Is.EqualTo(12));
            Assert.That(download.Status, Is.EqualTo(YouTubeDownloadStatus.Queued));
            Assert.That(download.RequestedAt.Kind, Is.EqualTo(DateTimeKind.Utc));

            var job = _jobs.Single();
            Assert.That(job.Type, Is.EqualTo(typeof(IYouTubeDownloadService)));
            Assert.That(job.Method.Name, Is.EqualTo(nameof(IYouTubeDownloadService.RunDownload)));
            Assert.That(job.Args.Single(), Is.EqualTo(download.Id));
        }

        [Test]
        public async Task Download_WhenTheLinkIsAlreadyDownloading_ShouldReturnConflict()
        {
            // Arrange
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, other.Id, VideoUrl, YouTubeDownloadStatus.Downloading);

            // Act
            var result = await _service.Download(new() { Url = VideoUrl });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Conflict));
            Assert.That(result.Error, Is.EqualTo("That's already downloading"));
            Assert.That(_jobs, Is.Empty);
        }

        [Test]
        public async Task Download_WhenTheLinkWasDownloadedBefore_ShouldDownloadItAgain()
        {
            // Arrange
            SetUpVideo();
            await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId, VideoUrl, YouTubeDownloadStatus.Failed);

            // Act
            var result = await _service.Download(new() { Url = VideoUrl });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(await DbContext.YouTubeDownloads.CountAsync(), Is.EqualTo(2));
        }

        [Test]
        public async Task Download_WhenNotAYouTubeLink_ShouldReturnBadRequest()
        {
            // Act
            var result = await _service.Download(new() { Url = "https://example.com/song.mp3" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("That isn't a YouTube link"));
            Assert.That(await DbContext.YouTubeDownloads.AnyAsync(), Is.False);
        }

        [Test]
        public async Task Download_WhenThereIsNothingThere_ShouldReturnNotFound()
        {
            // Arrange
            _ytDlpClient.Setup(x => x.GetInfo(VideoUrl)).ReturnsAsync((YtDlpInfo?)null);

            // Act
            var result = await _service.Download(new() { Url = VideoUrl });

            // Assert
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(_jobs, Is.Empty);
        }

        [Test]
        public async Task GetDownloads_ShouldListTheUsersDownloadsNewestFirst()
        {
            // Arrange
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId, title: "Older", requestedAt: new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
            await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId, status: YouTubeDownloadStatus.Done, title: "Newer",
                requestedAt: new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc));
            await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, other.Id, title: "Someone else's");

            // Act
            var result = await _service.GetDownloads();

            // Assert
            Assert.That(result.Enabled, Is.True);
            Assert.That(result.Downloads.Select(x => x.Title), Is.EqualTo(new[] { "Newer", "Older" }));
            Assert.That(result.Downloads[0].Status, Is.EqualTo(YouTubeDownloadStatus.Done));
            Assert.That(result.Downloads[0].Channel, Is.EqualTo("The Lowlands"));
        }

        [Test]
        public async Task GetDownloads_WhenNotSetUp_ShouldBeDisabled()
        {
            // Arrange
            _ytDlpClient.Setup(x => x.IsConfigured).Returns(false);
            await TestDatabaseSeedHelper.SeedYouTubeDownload(DbContext, _userId);

            // Act
            var result = await _service.GetDownloads();

            // Assert
            Assert.That(result.Enabled, Is.False);
            Assert.That(result.Downloads, Is.Empty);
        }
    }
}
