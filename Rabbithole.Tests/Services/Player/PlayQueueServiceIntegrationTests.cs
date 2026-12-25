using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Player;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Player
{
    [TestFixture]
    public class PlayQueueServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private PlayQueueService _playQueueService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _playQueueService = new PlayQueueService(_navidromeClient.Object, MockFactory.CreateCurrentUserHelper().Object);
        }

        [Test]
        public async Task GetPlayQueue_WhenSaved_ShouldReturnSongsCurrentAndPosition()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetPlayQueue(It.IsAny<NavidromeCredentials>())).ReturnsAsync(new NavidromePlayQueue
            {
                Current = "s-2",
                Position = 42_000,
                Changed = new DateTime(2026, 12, 25, 10, 30, 0, DateTimeKind.Utc),
                Entry = [new NavidromeSong { Id = "s-1", Title = "One" }, new NavidromeSong { Id = "s-2", Title = "Two" }]
            });

            // Act
            var queue = await _playQueueService.GetPlayQueue();

            // Assert
            Assert.That(queue.Songs.Select(x => x.Id), Is.EqualTo(new[] { "s-1", "s-2" }));
            Assert.That(queue.CurrentSongId, Is.EqualTo("s-2"));
            Assert.That(queue.PositionMs, Is.EqualTo(42_000));
            Assert.That(queue.ChangedAt, Is.EqualTo(new DateTime(2026, 12, 25, 10, 30, 0, DateTimeKind.Utc)));
        }

        [Test]
        public async Task GetPlayQueue_WhenNothingSaved_ShouldReturnEmptyQueue()
        {
            // Act
            var queue = await _playQueueService.GetPlayQueue();

            // Assert
            Assert.That(queue.Songs, Is.Empty);
            Assert.That(queue.CurrentSongId, Is.Null);
            Assert.That(queue.PositionMs, Is.Zero);
            Assert.That(queue.ChangedAt, Is.Null);
        }

        [Test]
        public async Task SavePlayQueue_ShouldClampNegativePositionToZero()
        {
            // Act
            var result = await _playQueueService.SavePlayQueue(new SavePlayQueueRequest { SongIds = ["s-1", "s-2"], CurrentSongId = "s-2", PositionMs = -5 });

            // Assert
            Assert.That(result.Success, Is.True);
            _navidromeClient.Verify(x => x.SavePlayQueue(It.IsAny<NavidromeCredentials>(), new[] { "s-1", "s-2" }, "s-2", 0), Times.Once);
        }

        [Test]
        public async Task SavePlayQueue_WithTooManySongs_ShouldReturnBadRequest()
        {
            // Arrange
            var songIds = Enumerable.Range(0, 1001).Select(x => $"s-{x}").ToArray();

            // Act
            var result = await _playQueueService.SavePlayQueue(new SavePlayQueueRequest { SongIds = songIds, PositionMs = 0 });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("The queue can hold up to 1000 songs"));
        }

        [Test]
        public async Task SavePlayQueue_WhenCurrentSongNotInQueue_ShouldReturnBadRequest()
        {
            // Act
            var result = await _playQueueService.SavePlayQueue(new SavePlayQueueRequest { SongIds = ["s-1"], CurrentSongId = "s-9", PositionMs = 0 });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("The current song isn't in the queue"));
            _navidromeClient.Verify(x => x.SavePlayQueue(It.IsAny<NavidromeCredentials>(), It.IsAny<string[]>(), It.IsAny<string?>(), It.IsAny<long>()), Times.Never);
        }

        [Test]
        public async Task SavePlayQueue_ShouldLeaveEpisodesOutOfNavidromesQueue()
        {
            // Act
            var result = await _playQueueService.SavePlayQueue(new SavePlayQueueRequest { SongIds = ["s-1", "episode-3", "s-2"], CurrentSongId = "s-2", PositionMs = 1500 });

            // Assert
            Assert.That(result.Success, Is.True);
            _navidromeClient.Verify(x => x.SavePlayQueue(It.IsAny<NavidromeCredentials>(), new[] { "s-1", "s-2" }, "s-2", 1500), Times.Once);
        }

        [Test]
        public async Task SavePlayQueue_WhenAnEpisodeIsPlaying_ShouldSaveTheSongAfterItAsCurrent()
        {
            // Act
            var result = await _playQueueService.SavePlayQueue(new SavePlayQueueRequest { SongIds = ["s-1", "episode-3", "bookpart-4", "s-2"], CurrentSongId = "episode-3", PositionMs = 90000 });

            // Assert
            Assert.That(result.Success, Is.True);
            _navidromeClient.Verify(x => x.SavePlayQueue(It.IsAny<NavidromeCredentials>(), new[] { "s-1", "s-2" }, "s-2", 0), Times.Once);
        }

        [Test]
        public async Task SavePlayQueue_WhenTheLastItemIsAnEpisode_ShouldSaveTheSongBeforeItAsCurrent()
        {
            // Act
            var result = await _playQueueService.SavePlayQueue(new SavePlayQueueRequest { SongIds = ["s-1", "s-2", "episode-3"], CurrentSongId = "episode-3", PositionMs = 90000 });

            // Assert
            Assert.That(result.Success, Is.True);
            _navidromeClient.Verify(x => x.SavePlayQueue(It.IsAny<NavidromeCredentials>(), new[] { "s-1", "s-2" }, "s-2", 0), Times.Once);
        }

        [Test]
        public async Task SavePlayQueue_WhenOnlyEpisodesAreQueued_ShouldSaveNoCurrentSong()
        {
            // Act
            var result = await _playQueueService.SavePlayQueue(new SavePlayQueueRequest { SongIds = ["episode-3"], CurrentSongId = "episode-3", PositionMs = 90000 });

            // Assert
            Assert.That(result.Success, Is.True);
            _navidromeClient.Verify(x => x.SavePlayQueue(It.IsAny<NavidromeCredentials>(), Array.Empty<string>(), null, 0), Times.Once);
        }

        [Test]
        public async Task SavePlayQueue_ShouldLeaveHostClipsOutOfNavidromesQueue()
        {
            // Act
            var result = await _playQueueService.SavePlayQueue(new SavePlayQueueRequest { SongIds = ["hostclip-1", "s-1", "hostclip-2", "s-2"], CurrentSongId = "s-1", PositionMs = 500 });

            // Assert
            Assert.That(result.Success, Is.True);
            _navidromeClient.Verify(x => x.SavePlayQueue(It.IsAny<NavidromeCredentials>(), new[] { "s-1", "s-2" }, "s-1", 500), Times.Once);
        }
    }
}
