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
    public class LibrarySearchServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private LibrarySearchService _librarySearchService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _librarySearchService = new LibrarySearchService(_navidromeClient.Object, MockFactory.CreateCurrentUserHelper().Object);
        }

        [Test]
        public async Task Search_ShouldTrimQueryAndMapEveryKind()
        {
            // Arrange
            _navidromeClient.Setup(x => x.Search(It.IsAny<NavidromeCredentials>(), "night", 6, 12, 30)).ReturnsAsync(new NavidromeSearchResult
            {
                Artist = [new NavidromeArtist { Id = "ar-1", Name = "Night Owls" }],
                Album = [new NavidromeAlbum { Id = "al-1", Name = "Night Drive" }],
                Song = [new NavidromeSong { Id = "s-1", Title = "Midnight" }]
            });

            // Act
            var result = await _librarySearchService.Search("  night ");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Artists.Single().Id, Is.EqualTo("ar-1"));
            Assert.That(result.Value.Albums.Single().Id, Is.EqualTo("al-1"));
            Assert.That(result.Value.Songs.Single().Id, Is.EqualTo("s-1"));
        }

        [TestCase("")]
        [TestCase("   ")]
        public async Task Search_WithEmptyQuery_ShouldReturnBadRequest(string query)
        {
            // Act
            var result = await _librarySearchService.Search(query);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Type something to search for"));
            _navidromeClient.Verify(x => x.Search(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never);
        }
    }
}
