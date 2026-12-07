using Moq;
using Rabbithole.Domain.DTOs.Lrclib;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Lrclib;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Lyrics;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Lyrics
{
    [TestFixture]
    public class LyricsServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private static readonly NavidromeSong _song = new() { Id = "s-1", Title = "Harbour Lights", Artist = "The Lowlands", Album = "Paper Moons", Duration = 201 };

        private Mock<INavidromeClient> _navidromeClient = null!;
        private Mock<ILrclibClient> _lrclibClient = null!;
        private LyricsService _lyricsService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _lrclibClient = MockFactory.CreateLrclibClient();
            _lyricsService = new LyricsService(_navidromeClient.Object, _lrclibClient.Object, MockFactory.CreateCurrentUserHelper().Object);
            _navidromeClient.Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), "s-1")).ReturnsAsync(_song);
        }

        private void SetUpNavidromeLyrics(params NavidromeStructuredLyrics[] lyrics)
        {
            _navidromeClient.Setup(x => x.GetLyrics(It.IsAny<NavidromeCredentials>(), "s-1")).ReturnsAsync(lyrics);
        }

        private void SetUpLrclib(LrclibTrack track)
        {
            _lrclibClient.Setup(x => x.GetLyrics("The Lowlands", "Harbour Lights", "Paper Moons", 201)).ReturnsAsync(track);
        }

        private static NavidromeStructuredLyrics Synced(int? offset, params (long Start, string Value)[] lines) => new()
        {
            Synced = true,
            Offset = offset,
            Line = [.. lines.Select(x => new NavidromeLyricsLine { Start = x.Start, Value = x.Value })]
        };

        private static NavidromeStructuredLyrics Plain(params string[] lines) => new()
        {
            Synced = false,
            Line = [.. lines.Select(x => new NavidromeLyricsLine { Value = x })]
        };

        [Test]
        public async Task GetLyrics_WhenSongMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _lyricsService.GetLyrics("missing");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Song not found"));
        }

        [Test]
        public async Task GetLyrics_WhenNavidromeHasSyncedLyrics_ShouldApplyTheOffsetAndSortTheLines()
        {
            // Arrange
            SetUpNavidromeLyrics(Synced(200, (5000, "Second "), (1000, "First\r"), (100, "")));

            // Act
            var result = await _lyricsService.GetLyrics("s-1");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value!.Source, Is.EqualTo(LyricsSource.Navidrome));
            Assert.That(result.Value.Synced, Is.True);
            Assert.That(result.Value.Lines.Select(x => x.StartMs), Is.EqualTo(new long?[] { 0, 800, 4800 }));
            Assert.That(result.Value.Lines.Select(x => x.Text), Is.EqualTo(new[] { "", "First", "Second" }));
            _lrclibClient.Verify(x => x.GetLyrics(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task GetLyrics_WhenNavidromeHasPlainAndSyncedLyrics_ShouldPickTheSyncedOnes()
        {
            // Arrange
            SetUpNavidromeLyrics(Plain("Plain words"), Synced(null, (1000, "Synced words")));

            // Act
            var result = await _lyricsService.GetLyrics("s-1");

            // Assert
            Assert.That(result.Value!.Synced, Is.True);
            Assert.That(result.Value.Lines.Single().Text, Is.EqualTo("Synced words"));
        }

        [Test]
        public async Task GetLyrics_WhenNavidromeHasPlainLyrics_ShouldReturnLinesWithoutTimes()
        {
            // Arrange
            SetUpNavidromeLyrics(Plain("Verse one", "", "", "Verse two"));

            // Act
            var result = await _lyricsService.GetLyrics("s-1");

            // Assert
            Assert.That(result.Value!.Source, Is.EqualTo(LyricsSource.Navidrome));
            Assert.That(result.Value.Synced, Is.False);
            Assert.That(result.Value.Lines.Select(x => x.Text), Is.EqualTo(new[] { "Verse one", "", "Verse two" }));
            Assert.That(result.Value.Lines.Select(x => x.StartMs), Is.All.Null);
        }

        [Test]
        public async Task GetLyrics_WhenSyncedLyricsAreMissingATime_ShouldTreatThemAsPlain()
        {
            // Arrange
            SetUpNavidromeLyrics(new NavidromeStructuredLyrics
            {
                Synced = true,
                Line = [new NavidromeLyricsLine { Start = 1000, Value = "Timed" }, new NavidromeLyricsLine { Value = "Untimed" }]
            });

            // Act
            var result = await _lyricsService.GetLyrics("s-1");

            // Assert
            Assert.That(result.Value!.Synced, Is.False);
            Assert.That(result.Value.Lines.Select(x => x.Text), Is.EqualTo(new[] { "Timed", "Untimed" }));
        }

        [Test]
        public async Task GetLyrics_WhenNavidromeHasNone_ShouldUseLrclibsSyncedLyrics()
        {
            // Arrange
            SetUpNavidromeLyrics(Plain("", "  "));
            SetUpLrclib(new LrclibTrack { SyncedLyrics = "[00:01.00] From LRCLIB\n[00:03.00] Line two", PlainLyrics = "From LRCLIB\nLine two" });

            // Act
            var result = await _lyricsService.GetLyrics("s-1");

            // Assert
            Assert.That(result.Value!.Source, Is.EqualTo(LyricsSource.Lrclib));
            Assert.That(result.Value.Synced, Is.True);
            Assert.That(result.Value.Lines.Select(x => x.StartMs), Is.EqualTo(new long?[] { 1000, 3000 }));
        }

        [Test]
        public async Task GetLyrics_WhenLrclibOnlyHasPlainLyrics_ShouldReturnThem()
        {
            // Arrange
            SetUpLrclib(new LrclibTrack { SyncedLyrics = "", PlainLyrics = "Plain from LRCLIB\n\nSecond verse" });

            // Act
            var result = await _lyricsService.GetLyrics("s-1");

            // Assert
            Assert.That(result.Value!.Source, Is.EqualTo(LyricsSource.Lrclib));
            Assert.That(result.Value.Synced, Is.False);
            Assert.That(result.Value.Lines.Select(x => x.Text), Is.EqualTo(new[] { "Plain from LRCLIB", "", "Second verse" }));
        }

        [Test]
        public async Task GetLyrics_WhenLrclibSaysInstrumental_ShouldSaySoWithNoLines()
        {
            // Arrange
            SetUpLrclib(new LrclibTrack { Instrumental = true });

            // Act
            var result = await _lyricsService.GetLyrics("s-1");

            // Assert
            Assert.That(result.Value!.Source, Is.EqualTo(LyricsSource.Lrclib));
            Assert.That(result.Value.Instrumental, Is.True);
            Assert.That(result.Value.Lines, Is.Empty);
        }

        [Test]
        public async Task GetLyrics_WhenNeitherHasLyrics_ShouldSucceedWithNoLines()
        {
            // Arrange
            SetUpLrclib(new LrclibTrack { SyncedLyrics = null, PlainLyrics = "" });

            // Act
            var result = await _lyricsService.GetLyrics("s-1");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value!.Source, Is.EqualTo(LyricsSource.None));
            Assert.That(result.Value.Lines, Is.Empty);
        }

        [Test]
        public async Task GetLyrics_WhenNavidromeLyricsFail_ShouldStillTryLrclib()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetLyrics(It.IsAny<NavidromeCredentials>(), "s-1")).ThrowsAsync(new ExternalServiceException("No getLyricsBySongId"));
            SetUpLrclib(new LrclibTrack { SyncedLyrics = "[00:01.00] From LRCLIB" });

            // Act
            var result = await _lyricsService.GetLyrics("s-1");

            // Assert
            Assert.That(result.Value!.Source, Is.EqualTo(LyricsSource.Lrclib));
        }

        [Test]
        public async Task GetLyrics_WhenLrclibFails_ShouldSucceedWithNoLines()
        {
            // Arrange
            _lrclibClient
                .Setup(x => x.GetLyrics(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                .ThrowsAsync(new ExternalServiceException("Could not reach LRCLIB"));

            // Act
            var result = await _lyricsService.GetLyrics("s-1");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value!.Source, Is.EqualTo(LyricsSource.None));
        }

        [Test]
        public async Task GetLyrics_WhenTheSongHasNoArtist_ShouldNotAskLrclib()
        {
            // Arrange
            _navidromeClient
                .Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), "s-2"))
                .ReturnsAsync(new NavidromeSong { Id = "s-2", Title = "Untitled", Duration = 100 });

            // Act
            var result = await _lyricsService.GetLyrics("s-2");

            // Assert
            Assert.That(result.Value!.Source, Is.EqualTo(LyricsSource.None));
            _lrclibClient.Verify(x => x.GetLyrics(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task GetLyrics_WhenNavidromeIsUnreachable_ShouldThrow()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), "s-1")).ThrowsAsync(new ExternalServiceException("Could not reach Navidrome"));
            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _lyricsService.GetLyrics("s-1"));
        }
    }
}
