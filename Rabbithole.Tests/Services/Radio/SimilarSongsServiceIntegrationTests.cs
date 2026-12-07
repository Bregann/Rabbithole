using Moq;
using Rabbithole.Domain.DTOs.AudioMuse;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.AudioMuse;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Services.Radio;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Radio
{
    [TestFixture]
    public class SimilarSongsServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<IAudioMuseClient> _audioMuseClient = null!;
        private Mock<INavidromeClient> _navidromeClient = null!;
        private SimilarSongsService _similarSongsService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _audioMuseClient = MockFactory.CreateAudioMuseClient();
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _similarSongsService = new SimilarSongsService(_audioMuseClient.Object, _navidromeClient.Object, MockFactory.CreateCurrentUserHelper().Object);
        }

        private void SetUpLibrary(params string[] songIds)
        {
            _navidromeClient
                .Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), It.IsAny<string>()))
                .ReturnsAsync((NavidromeCredentials _, string id) => songIds.Contains(id) ? new NavidromeSong { Id = id, Title = $"Song {id}" } : null);
        }

        private void SetUpAudioMuse(string songId, params string[] similarIds)
        {
            _audioMuseClient
                .Setup(x => x.GetSimilarTracks(songId, It.IsAny<int>()))
                .ReturnsAsync([.. similarIds.Select((id, index) => new AudioMuseSimilarTrack { ItemId = id, Distance = index / 10.0 })]);
        }

        private void SetUpNavidromeSimilar(string songId, params string[] similarIds)
        {
            _navidromeClient
                .Setup(x => x.GetSimilarSongs(It.IsAny<NavidromeCredentials>(), songId, It.IsAny<int>()))
                .ReturnsAsync([.. similarIds.Select(id => new NavidromeSong { Id = id, Title = $"Song {id}" })]);
        }

        [Test]
        public async Task GetSimilarSongs_WhenAudioMuseKnowsTheSong_ShouldLookUpItsSongsInOrder()
        {
            // Arrange
            SetUpLibrary("s-2", "s-3", "s-4");
            SetUpAudioMuse("s-1", "s-4", "s-1", "s-2", "s-gone", "s-3", "s-2");

            // Act
            var result = await _similarSongsService.GetSimilarSongs("s-1", 25);

            // Assert
            Assert.That(result.Select(x => x.Id), Is.EqualTo(new[] { "s-4", "s-2", "s-3" }));
            _audioMuseClient.Verify(x => x.GetSimilarTracks("s-1", 25), Times.Once);
            _navidromeClient.Verify(x => x.GetSimilarSongs(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task GetSimilarSongs_WhenAudioMuseIsNotSetUpOrHasNotAnalysedTheSong_ShouldUseNavidrome()
        {
            // Arrange
            _audioMuseClient.Setup(x => x.GetSimilarTracks("s-1", 25)).ReturnsAsync((AudioMuseSimilarTrack[]?)null);
            SetUpNavidromeSimilar("s-1", "s-7", "s-1", "s-8");

            // Act
            var result = await _similarSongsService.GetSimilarSongs("s-1", 25);

            // Assert
            Assert.That(result.Select(x => x.Id), Is.EqualTo(new[] { "s-7", "s-8" }));
            _navidromeClient.Verify(x => x.GetSimilarSongs(It.IsAny<NavidromeCredentials>(), "s-1", 25), Times.Once);
        }

        [Test]
        public async Task GetSimilarSongs_WhenAudioMuseFails_ShouldFallBackToNavidrome()
        {
            // Arrange
            _audioMuseClient.Setup(x => x.GetSimilarTracks("s-1", 25)).ThrowsAsync(new ExternalServiceException("Could not reach AudioMuse"));
            SetUpNavidromeSimilar("s-1", "s-7");

            // Act
            var result = await _similarSongsService.GetSimilarSongs("s-1", 25);

            // Assert
            Assert.That(result.Select(x => x.Id), Is.EqualTo(new[] { "s-7" }));
        }

        [Test]
        public async Task GetSimilarSongs_WhenNoneOfAudioMusesSongsAreInTheLibrary_ShouldFallBackToNavidrome()
        {
            // Arrange
            SetUpLibrary();
            SetUpAudioMuse("s-1", "s-gone", "s-also-gone");
            SetUpNavidromeSimilar("s-1", "s-7");

            // Act
            var result = await _similarSongsService.GetSimilarSongs("s-1", 25);

            // Assert
            Assert.That(result.Select(x => x.Id), Is.EqualTo(new[] { "s-7" }));
        }

        [Test]
        public async Task GetSimilarSongs_WhenNeitherKnowsAnySimilarSongs_ShouldReturnEmpty()
        {
            // Arrange
            SetUpAudioMuse("s-1");

            // Act
            var result = await _similarSongsService.GetSimilarSongs("s-1", 25);

            // Assert
            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task GetSimilarSongs_WhenNavidromeIsUnreachable_ShouldThrowExternalServiceException()
        {
            // Arrange
            _navidromeClient
                .Setup(x => x.GetSimilarSongs(It.IsAny<NavidromeCredentials>(), "s-1", 25))
                .ThrowsAsync(new ExternalServiceException("Could not reach Navidrome"));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _similarSongsService.GetSimilarSongs("s-1", 25));
        }
    }
}
