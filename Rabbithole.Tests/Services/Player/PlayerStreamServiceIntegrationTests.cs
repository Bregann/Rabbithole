using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Player;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Player
{
    [TestFixture]
    public class PlayerStreamServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private PlayerStreamService _playerStreamService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _playerStreamService = new PlayerStreamService(_navidromeClient.Object, MockFactory.CreateCurrentUserHelper().Object);
        }

        [TestCase(StreamQuality.High, 320, "mp3")]
        [TestCase(StreamQuality.Medium, 192, "mp3")]
        [TestCase(StreamQuality.Low, 128, "mp3")]
        [TestCase(StreamQuality.Original, 0, null)]
        public async Task Stream_ShouldAskForTheQualitysBitRateAndPassTheRangeThrough(StreamQuality quality, int expectedBitRate, string? expectedFormat)
        {
            // Arrange
            _navidromeClient.Setup(x => x.Stream(It.IsAny<NavidromeCredentials>(), "s-1", expectedBitRate, expectedFormat, "bytes=100-"))
                .ReturnsAsync(() => new NavidromeBinaryResponse
                {
                    Content = new MemoryStream([1, 2, 3]),
                    ContentType = "audio/mpeg",
                    ContentLength = 3,
                    ContentRange = "bytes 100-102/103",
                    IsPartial = true,
                    AcceptsRanges = true
                });

            // Act
            var result = await _playerStreamService.Stream("s-1", quality, "bytes=100-");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(result.Value.ContentLength, Is.EqualTo(3));
            Assert.That(result.Value.ContentRange, Is.EqualTo("bytes 100-102/103"));
            Assert.That(result.Value.IsPartial, Is.True);
            Assert.That(result.Value.AcceptsRanges, Is.True);
            await result.Value.Content.DisposeAsync();
        }

        [Test]
        public async Task Stream_WhenSongMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _playerStreamService.Stream("missing", StreamQuality.High, null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Song not found"));
        }
    }
}
