using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Library;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Library
{
    [TestFixture]
    public class LibraryCoverArtServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private LibraryCoverArtService _libraryCoverArtService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _libraryCoverArtService = new LibraryCoverArtService(_navidromeClient.Object, MockFactory.CreateCurrentUserHelper().Object);
        }

        [TestCase(1, 64)]
        [TestCase(64, 64)]
        [TestCase(65, 160)]
        [TestCase(300, 300)]
        [TestCase(601, 600)]
        [TestCase(5000, 600)]
        public async Task GetCoverArt_ShouldSnapToAKnownSize(int requested, int expected)
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetCoverArt(It.IsAny<NavidromeCredentials>(), "al-1", expected))
                .ReturnsAsync(() => new NavidromeBinaryResponse { Content = new MemoryStream([1, 2, 3]), ContentType = "image/jpeg" });

            // Act
            var result = await _libraryCoverArtService.GetCoverArt("al-1", requested);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("image/jpeg"));
            await result.Value.Content.DisposeAsync();
        }

        [Test]
        public async Task GetCoverArt_WhenCoverMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _libraryCoverArtService.GetCoverArt("missing", 300);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Cover art not found"));
        }
    }
}
