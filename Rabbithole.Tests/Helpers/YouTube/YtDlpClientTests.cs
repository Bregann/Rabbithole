using Moq;
using Rabbithole.Domain.DTOs.Processes;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.YouTube;
using Rabbithole.Domain.Interfaces.Helpers.Processes;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.YouTube
{
    [TestFixture]
    public class YtDlpClientTests
    {
        private const string VideoUrl = "https://www.youtube.com/watch?v=testVideo01";

        // Trimmed from yt-dlp --dump-single-json for a YouTube Music video, and with --flat-playlist for a playlist
        private const string VideoJson = """
            {"_type":"video","id":"testVideo01","title":"Harbour Lights (Official Audio)","track":"Harbour Lights","artist":"The Lowlands",
             "channel":"The Lowlands - Topic","uploader":"The Lowlands - Topic","duration":214.0,"thumbnail":"https://i.ytimg.com/vi/testVideo01/maxresdefault.jpg"}
            """;

        private const string PlaylistJson = """
            {"_type":"playlist","id":"PL123","title":"Late Night Sessions","channel":"Kestrel & Vine","playlist_count":2,
             "thumbnails":[{"url":"https://i.ytimg.com/small.jpg"},{"url":"https://i.ytimg.com/large.jpg"}],
             "entries":[{"_type":"url","id":"a1","title":"Satellite Heart","duration":241},{"_type":"url","id":"a2","title":"Ground Control","duration":263}]}
            """;

        private Mock<IProcessRunner> _processRunner = null!;
        private string _folder = null!;
        private List<IReadOnlyList<string>> _calls = null!;

        [SetUp]
        public void SetUp()
        {
            _processRunner = MockFactory.CreateProcessRunner();
            _folder = Directory.CreateTempSubdirectory("rabbithole-youtube-").FullName;
            _calls = [];
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_folder, recursive: true);
        }

        private YtDlpClient CreateClient(string? folder = "use-temp")
        {
            var settings = new Dictionary<EnvironmentalSettingEnum, string>();

            if (folder != null)
            {
                settings[EnvironmentalSettingEnum.YouTubeDownloadPath] = folder == "use-temp" ? _folder : folder;
            }

            return new YtDlpClient(_processRunner.Object, MockFactory.CreateEnvironmentalSettingHelper(settings).Object);
        }

        private void SetUpRun(int exitCode, string output = "", string error = "", params string[] lines)
        {
            _processRunner
                .Setup(x => x.Run("yt-dlp", It.IsAny<IReadOnlyList<string>>(), It.IsAny<TimeSpan>(), It.IsAny<Action<string>?>()))
                .Callback((string _, IReadOnlyList<string> arguments, TimeSpan _, Action<string>? onLine) =>
                {
                    _calls.Add(arguments);

                    foreach (var line in lines)
                    {
                        onLine?.Invoke(line);
                    }
                })
                .ReturnsAsync(new ProcessResult { ExitCode = exitCode, Output = output, Error = error });
        }

        [Test]
        public void IsConfigured_ShouldFollowTheDownloadPathSetting()
        {
            // Act & Assert
            Assert.That(CreateClient().IsConfigured, Is.True);
            Assert.That(CreateClient("").IsConfigured, Is.False);
            Assert.That(CreateClient(null).IsConfigured, Is.False);
        }

        [Test]
        public void CheckDownloadFolder_WhenTheFolderCanBeWritten_ShouldLeaveNothingBehind()
        {
            // Arrange
            var client = CreateClient();

            // Act
            client.CheckDownloadFolder();

            // Assert
            Assert.That(Directory.EnumerateFileSystemEntries(_folder), Is.Empty);
        }

        [Test]
        public void CheckDownloadFolder_WhenTheFolderIsMissing_ShouldThrow()
        {
            // Arrange
            var client = CreateClient(Path.Combine(_folder, "not-mounted"));

            // Act / Assert
            Assert.Throws<ExternalServiceException>(() => client.CheckDownloadFolder());
        }

        [Test]
        public void CheckDownloadFolder_WhenNotSetUp_ShouldThrow()
        {
            // Arrange
            var client = CreateClient(null);

            // Act / Assert
            Assert.Throws<InvalidOperationException>(() => client.CheckDownloadFolder());
        }

        [Test]
        public async Task GetInfo_ForAVideo_ShouldReadYtDlpsDetails()
        {
            // Arrange
            SetUpRun(0, VideoJson);

            // Act
            var info = await CreateClient().GetInfo(VideoUrl);

            // Assert
            Assert.That(info, Is.Not.Null);
            Assert.That(info!.Type, Is.EqualTo("video"));
            Assert.That(info.Track, Is.EqualTo("Harbour Lights"));
            Assert.That(info.Artist, Is.EqualTo("The Lowlands"));
            Assert.That(info.Duration, Is.EqualTo(214));
            Assert.That(info.Thumbnail, Does.EndWith("maxresdefault.jpg"));
            Assert.That(_calls.Single().TakeLast(2), Is.EqualTo(new[] { "--", VideoUrl }));
            Assert.That(_calls.Single(), Does.Contain("--no-playlist"));
        }

        [Test]
        public async Task GetInfo_ForAPlaylist_ShouldReadItsEntries()
        {
            // Arrange
            SetUpRun(0, PlaylistJson);

            // Act
            var info = await CreateClient().GetInfo("https://www.youtube.com/playlist?list=PL123");

            // Assert
            Assert.That(info!.Type, Is.EqualTo("playlist"));
            Assert.That(info.PlaylistCount, Is.EqualTo(2));
            Assert.That(info.Entries.Select(x => x.Title), Is.EqualTo(new[] { "Satellite Heart", "Ground Control" }));
            Assert.That(info.Thumbnails.Last().Url, Is.EqualTo("https://i.ytimg.com/large.jpg"));
        }

        [TestCase("ERROR: [youtube] testVideo01: Video unavailable")]
        [TestCase("ERROR: [youtube] testVideo01: Private video. Sign in if you've been granted access to this video")]
        [TestCase("ERROR: [youtube:tab] PL123: The playlist does not exist.")]
        public async Task GetInfo_WhenThereIsNothingThere_ShouldReturnNull(string error)
        {
            // Arrange
            SetUpRun(1, error: error);

            // Act & Assert
            Assert.That(await CreateClient().GetInfo(VideoUrl), Is.Null);
        }

        [Test]
        public async System.Threading.Tasks.Task GetInfo_WhenYtDlpFails_ShouldThrowExternalServiceException()
        {
            // Arrange
            SetUpRun(1, error: "ERROR: [youtube] testVideo01: Sign in to confirm you're not a bot");

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ExternalServiceException>(() => CreateClient().GetInfo(VideoUrl));
            Assert.That(ex.Message, Is.EqualTo("yt-dlp couldn't read that link: Sign in to confirm you're not a bot"));
        }

        [Test]
        public async System.Threading.Tasks.Task GetInfo_WhenTheOutputIsNotJson_ShouldThrowExternalServiceException()
        {
            // Arrange
            SetUpRun(0, "not json");
            await

                        // Act & Assert
                        Assert.ThrowsAsync<ExternalServiceException>(() => CreateClient().GetInfo(VideoUrl));
        }

        [Test]
        public async Task Download_ShouldSaveIntoTheFolderAndReportProgressAndFiles()
        {
            // Arrange
            List<double> progress = [];
            SetUpRun(0, lines:
            [
                "[rabbithole-progress] 0 1000 1 2",
                "[rabbithole-progress] 1000 1000 1 2",
                "[rabbithole-saved] /youtube/Satellite Heart.m4a",
                "[rabbithole-progress] 500 1000 2 2",
                "[rabbithole-saved] /youtube/Ground Control.m4a"
            ]);

            // Act
            var result = await CreateClient().Download("https://www.youtube.com/playlist?list=PL123", 100, progress.Add);

            // Assert
            Assert.That(result.SavedCount, Is.EqualTo(2));
            Assert.That(result.Error, Is.Null);
            Assert.That(progress, Is.EqualTo(new[] { 0, 0.5, 0.75 }));

            var arguments = _calls.Single();
            Assert.That(arguments.TakeLast(2), Is.EqualTo(new[] { "--", "https://www.youtube.com/playlist?list=PL123" }));
            Assert.That(arguments[arguments.ToList().IndexOf("--paths") + 1], Is.EqualTo(_folder));
            Assert.That(arguments[arguments.ToList().IndexOf("--playlist-end") + 1], Is.EqualTo("100"));
            Assert.That(arguments, Does.Contain("--embed-metadata"));
        }

        [Test]
        public async Task Download_WhenSomeVideosFail_ShouldGiveTheFirstError()
        {
            // Arrange
            SetUpRun(1, error: "ERROR: [youtube] a2: Video unavailable", lines: "[rabbithole-saved] /youtube/Satellite Heart.m4a");

            // Act
            var result = await CreateClient().Download("https://www.youtube.com/playlist?list=PL123", 100, _ => { });

            // Assert
            Assert.That(result.SavedCount, Is.EqualTo(1));
            Assert.That(result.Error, Is.EqualTo("Video unavailable"));
        }

        [Test]
        public async System.Threading.Tasks.Task Download_WhenTheFolderIsMissing_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient(Path.Combine(_folder, "not-mounted"));

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ExternalServiceException>(() => client.Download(VideoUrl, 1, _ => { }));
            Assert.That(ex.Message, Does.StartWith("The YouTube download folder"));
            _processRunner.VerifyNoOtherCalls();
        }

        [Test]
        public async System.Threading.Tasks.Task Download_WhenNotSetUp_ShouldThrowInvalidOperationException()
        {
            await
                        // Act & Assert
                        Assert.ThrowsAsync<InvalidOperationException>(() => CreateClient(null).Download(VideoUrl, 1, _ => { }));
        }

        [Test]
        public async Task Update_ShouldRunYtDlpsOwnUpdate()
        {
            // Arrange
            SetUpRun(0, "Latest version: stable@2026.12.01\nyt-dlp is up to date (stable@2026.12.01)\n");

            // Act
            await CreateClient().Update();

            // Assert
            Assert.That(_calls.Single(), Is.EqualTo(new[] { "--update" }));
        }

        [Test]
        public async Task Update_WhenItFails_ShouldNotThrow()
        {
            // Arrange
            SetUpRun(1, error: "ERROR: Unable to write to /app/tools/yt-dlp; try running as administrator");

            // Act & Assert
            await CreateClient().Update();
            Assert.That(_calls, Has.Count.EqualTo(1));
        }
    }
}
