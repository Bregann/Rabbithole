using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Helpers.Discord;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Discord;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Discord
{
    [TestFixture]
    public class DiscordCoverServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private int _userId;
        private PresenceCoverStore _presenceCoverStore = null!;
        private Mock<INavidromeClient> _navidromeClient = null!;
        private DiscordCoverService _discordCoverService = null!;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _presenceCoverStore = new PresenceCoverStore(TimeProvider.System);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _discordCoverService = new DiscordCoverService(_presenceCoverStore, MockFactory.CreateUserCredentialsHelper(_userId).Object, _navidromeClient.Object);
        }

        [Test]
        public async Task GetPresenceCoverArt_ShouldReturnTheCoverAsTheCodesUser()
        {
            // Arrange
            var code = _presenceCoverStore.Add(_userId, "al-1");
            _navidromeClient.Setup(x => x.GetCoverArt(It.Is<NavidromeCredentials>(c => c.Username == $"user{_userId}"), "al-1", 512))
                .ReturnsAsync(() => new NavidromeBinaryResponse { Content = new MemoryStream([9]), ContentType = "image/jpeg" });

            // Act
            var result = await _discordCoverService.GetPresenceCoverArt(code);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("image/jpeg"));
            await result.Value.Content.DisposeAsync();
        }

        [Test]
        public async Task GetPresenceCoverArt_WhenCoverMissing_ShouldReturnNotFound()
        {
            // Arrange
            var code = _presenceCoverStore.Add(_userId, "missing");

            // Act
            var result = await _discordCoverService.GetPresenceCoverArt(code);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Cover art not found"));
        }

        [Test]
        public async Task GetPresenceCoverArt_WhenCodeUnknown_ShouldReturnUnauthorized()
        {
            // Act
            var result = await _discordCoverService.GetPresenceCoverArt("not-a-real-code");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Unauthorized));
            Assert.That(result.Error, Is.EqualTo("This cover link has expired"));
        }

        [Test]
        public async Task GetPresenceCoverArt_WhenUserNoLongerExists_ShouldReturnUnauthorized()
        {
            // Arrange
            var code = _presenceCoverStore.Add(999, "al-1");

            // Act
            var result = await _discordCoverService.GetPresenceCoverArt(code);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Unauthorized));
            Assert.That(result.Error, Is.EqualTo("This cover link has expired"));
            _navidromeClient.Verify(x => x.GetCoverArt(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }
    }
}
