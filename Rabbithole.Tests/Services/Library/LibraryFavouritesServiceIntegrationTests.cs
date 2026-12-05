using Moq;
using Rabbithole.Domain.DTOs.Library.Requests;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Library;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Library
{
    [TestFixture]
    public class LibraryFavouritesServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private LibraryFavouritesService _libraryFavouritesService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _libraryFavouritesService = new LibraryFavouritesService(_navidromeClient.Object, MockFactory.CreateCurrentUserHelper().Object);
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task SetFavourite_WhenSongExists_ShouldStarOrUnstarIt(bool isFavourite)
        {
            // Arrange
            _navidromeClient.Setup(x => x.SetStarred(It.IsAny<NavidromeCredentials>(), "s-1", isFavourite)).ReturnsAsync(true);

            // Act
            var result = await _libraryFavouritesService.SetFavourite(new SetFavouriteRequest { Id = "s-1", IsFavourite = isFavourite });

            // Assert
            Assert.That(result.Success, Is.True);
            _navidromeClient.Verify(x => x.SetStarred(It.IsAny<NavidromeCredentials>(), "s-1", isFavourite), Times.Once);
        }

        [Test]
        public async Task SetFavourite_WhenSongMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _libraryFavouritesService.SetFavourite(new SetFavouriteRequest { Id = "missing", IsFavourite = true });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Song not found"));
        }
    }
}
