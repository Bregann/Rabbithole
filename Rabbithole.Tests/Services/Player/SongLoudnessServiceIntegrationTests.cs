using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Loudness;
using Rabbithole.Domain.Interfaces.Helpers.Loudness;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Services.Player;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Player
{
    [TestFixture]
    public class SongLoudnessServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private Mock<ILoudnessMeter> _loudnessMeter = null!;
        private LoudnessQueueHelper _queue = null!;
        private TestTimeProvider _timeProvider = null!;
        private SongLoudnessService _songLoudnessService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _timeProvider = new TestTimeProvider(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _navidromeClient.Setup(x => x.Ping(It.IsAny<NavidromeCredentials>())).ReturnsAsync(true);
            _navidromeClient.Setup(x => x.Stream(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), 0, null, null))
                .ReturnsAsync(() => new NavidromeBinaryResponse { Content = new MemoryStream([1]), ContentType = "audio/flac" });
            _loudnessMeter = new Mock<ILoudnessMeter>();
            _loudnessMeter.Setup(x => x.Measure(It.IsAny<Stream>())).ReturnsAsync(-10.5);
            _queue = new LoudnessQueueHelper(_timeProvider);
            _songLoudnessService = new SongLoudnessService(DbContext, _navidromeClient.Object, MockFactory.CreateUserCredentialsHelper(_userId).Object,
                _loudnessMeter.Object, _queue, _timeProvider);
        }

        private static NavidromeSong Song(string id, double? gain = null, long size = 100) =>
            new() { Id = id, Title = id, Size = size, ReplayGain = gain == null ? null : new NavidromeReplayGain { TrackGain = gain, TrackPeak = 0.9 } };

        private void LibraryHolds(params NavidromeSong[] songs)
        {
            _navidromeClient.Setup(x => x.GetSongs(It.IsAny<NavidromeCredentials>(), It.IsAny<int>(), It.IsAny<int>()))
                .ReturnsAsync((NavidromeCredentials _, int count, int offset) => [.. songs.Skip(offset).Take(count)]);

            foreach (var song in songs)
            {
                _navidromeClient.Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), song.Id)).ReturnsAsync(song);
            }
        }

        private Task<Dictionary<string, double?>> Saved() => DbContext.SongLoudness.AsNoTracking().ToDictionaryAsync(x => x.SongId, x => x.LoudnessLufs);

        [Test]
        public async Task MeasureSongs_ShouldUseTheTagElseMeasure()
        {
            // Arrange
            LibraryHolds(Song("tagged", -8), Song("untagged"));

            // Act
            await _songLoudnessService.MeasureSongs(_userId, ["tagged", "untagged", "gone"]);

            // Assert
            Assert.That(await Saved(), Is.EquivalentTo(new Dictionary<string, double?> { ["tagged"] = -10, ["untagged"] = -10.5 }));
            _loudnessMeter.Verify(x => x.Measure(It.IsAny<Stream>()), Times.Once);
        }

        [Test]
        public async Task MeasureSongs_WhenItCantBeMeasured_ShouldRememberThat()
        {
            // Arrange
            LibraryHolds(Song("silent"));
            _loudnessMeter.Setup(x => x.Measure(It.IsAny<Stream>())).ReturnsAsync((double?)null);

            // Act
            await _songLoudnessService.MeasureSongs(_userId, ["silent"]);

            // Assert
            Assert.That(await Saved(), Is.EquivalentTo(new Dictionary<string, double?> { ["silent"] = null }));
        }

        [Test]
        public async Task MeasureSongs_WhenOneFails_ShouldStillDoTheRestAndLetItBeAskedForAgain()
        {
            // Arrange
            LibraryHolds(Song("bad"), Song("good"));
            _loudnessMeter.SetupSequence(x => x.Measure(It.IsAny<Stream>())).ThrowsAsync(new ExternalServiceException("ffmpeg took too long")).ReturnsAsync(-14);
            _queue.Claim(["bad", "good"]);

            // Act
            await _songLoudnessService.MeasureSongs(_userId, ["bad", "good"]);

            // Assert
            Assert.That(await Saved(), Is.EquivalentTo(new Dictionary<string, double?> { ["good"] = -14 }));
            Assert.That(_queue.Claim(["bad"]), Is.EqualTo(new[] { "bad" }));
        }

        [Test]
        public async Task MeasureSongs_ForAUserWhosGone_ShouldDoNothing()
        {
            // Arrange
            LibraryHolds(Song("untagged"));

            // Act
            await _songLoudnessService.MeasureSongs(999, ["untagged"]);

            // Assert
            Assert.That(await Saved(), Is.Empty);
        }

        [Test]
        public async Task MeasureLibrary_ShouldCheckEverySongOnceAcrossPages()
        {
            // Arrange
            LibraryHolds([.. Enumerable.Range(0, SongLoudnessService.PageSize + 3).Select(x => Song($"s-{x}", -5))]);

            // Act
            await _songLoudnessService.MeasureLibrary();

            // Assert
            Assert.That(await Saved(), Has.Count.EqualTo(SongLoudnessService.PageSize + 3));
        }

        [Test]
        public async Task MeasureLibrary_ShouldOnlyCheckNewAndReplacedFiles()
        {
            // Arrange
            LibraryHolds(Song("same"), Song("replaced", size: 250), Song("new"));
            DbContext.SongLoudness.AddRange(
                new SongLoudness { SongId = "same", LoudnessLufs = -20, FileSizeBytes = 100, CheckedAt = DateTime.UtcNow },
                new SongLoudness { SongId = "replaced", LoudnessLufs = -20, FileSizeBytes = 100, CheckedAt = DateTime.UtcNow });
            await DbContext.SaveChangesAsync();

            // Act
            await _songLoudnessService.MeasureLibrary();

            // Assert
            Assert.That(await Saved(), Is.EquivalentTo(new Dictionary<string, double?> { ["same"] = -20, ["replaced"] = -10.5, ["new"] = -10.5 }));
        }

        [Test]
        public async Task MeasureLibrary_WhenItsTimeIsUp_ShouldLeaveTheRestForNextTime()
        {
            // Arrange
            LibraryHolds(Song("s-1"), Song("s-2"), Song("s-3"));
            _loudnessMeter.Setup(x => x.Measure(It.IsAny<Stream>()))
                .Callback(() => _timeProvider.Advance(SongLoudnessService.LibraryRunLength / 2))
                .ReturnsAsync(-9);

            // Act
            await _songLoudnessService.MeasureLibrary();
            var afterOneRun = (await Saved()).Count;
            await _songLoudnessService.MeasureLibrary();

            // Assert
            Assert.That(afterOneRun, Is.EqualTo(2));
            Assert.That(await Saved(), Has.Count.EqualTo(3));
        }

        [Test]
        public async Task MeasureLibrary_WhenEverythingFails_ShouldGiveUp()
        {
            // Arrange
            LibraryHolds([.. Enumerable.Range(0, 20).Select(x => Song($"s-{x}"))]);
            _loudnessMeter.Setup(x => x.Measure(It.IsAny<Stream>())).ThrowsAsync(new ExternalServiceException("ffmpeg isn't installed"));

            // Act
            await _songLoudnessService.MeasureLibrary();

            // Assert
            Assert.That(await Saved(), Is.Empty);
            _loudnessMeter.Verify(x => x.Measure(It.IsAny<Stream>()), Times.Exactly(SongLoudnessService.MaxFailuresInARow));
        }

        [Test]
        public async Task MeasureLibrary_WhenNavidromeRejectsAUser_ShouldSkipThem()
        {
            // Arrange
            LibraryHolds(Song("s-1", -5));
            _navidromeClient.Setup(x => x.Ping(It.IsAny<NavidromeCredentials>())).ReturnsAsync(false);

            // Act
            await _songLoudnessService.MeasureLibrary();

            // Assert
            Assert.That(await Saved(), Is.Empty);
        }
    }
}
