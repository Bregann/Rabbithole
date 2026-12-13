using Microsoft.Extensions.Caching.Memory;
using Moq;
using Rabbithole.Domain.DTOs.Deezer;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Deezer;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Discover;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Discover
{
    [TestFixture]
    public class ArtistGraphServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<IDeezerClient> _deezerClient = null!;
        private Mock<INavidromeClient> _navidromeClient = null!;
        private MemoryCache _memoryCache = null!;
        private ArtistGraphService _artistGraphService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _deezerClient = MockFactory.CreateDeezerClient();
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _memoryCache = new MemoryCache(new MemoryCacheOptions());
            _artistGraphService = CreateService(_deezerClient);

            // Ada Wren (1) is related to Cinder Coast (2) and Mara Lune (3); Cinder Coast likes Mara Lune back and brings Saltmarsh (4)
            _deezerClient.Setup(x => x.SearchArtists("Ada Wren", It.IsAny<int>())).ReturnsAsync([Artist(9, "Ada Wren Tribute"), Artist(1, "Ada Wren")]);
            _deezerClient.Setup(x => x.GetArtist(1)).ReturnsAsync(Artist(1, "Ada Wren"));
            _deezerClient.Setup(x => x.GetRelatedArtists(1, It.IsAny<int>())).ReturnsAsync([Artist(2, "Cinder Coast"), Artist(3, "Mara Lune")]);
            _deezerClient.Setup(x => x.GetRelatedArtists(2, It.IsAny<int>())).ReturnsAsync([Artist(1, "Ada Wren"), Artist(3, "Mara Lune"), Artist(4, "Saltmarsh")]);
            _deezerClient.Setup(x => x.GetRelatedArtists(3, It.IsAny<int>())).ReturnsAsync([Artist(2, "Cinder Coast"), Artist(4, "Saltmarsh")]);
        }

        [TearDown]
        public void DisposeCache()
        {
            _memoryCache.Dispose();
        }

        private ArtistGraphService CreateService(Mock<IDeezerClient> deezerClient)
        {
            return new ArtistGraphService(deezerClient.Object, _navidromeClient.Object, MockFactory.CreateCurrentUserHelper(_userId).Object, _memoryCache);
        }

        private static DeezerArtist Artist(long id, string name) => new() { Id = id, Name = name, PictureMedium = $"https://img.test/{id}.jpg", NbFan = (int)id * 100 };

        [Test]
        public async Task GetArtistGraph_ByName_ShouldBuildTwoRingsWithCrossLinks()
        {
            // Act
            var result = await _artistGraphService.GetArtistGraph("Ada Wren", null);

            // Assert
            Assert.That(result.Success, Is.True);
            var graph = result.Value!;
            Assert.That(graph.Centre.DeezerId, Is.EqualTo(1));
            Assert.That(graph.Centre.Ring, Is.Zero);
            Assert.That(graph.Artists.Select(x => (x.DeezerId, x.Ring)), Is.EqualTo(new[] { (2L, 1), (3L, 1), (4L, 2) }));
            Assert.That(graph.Artists[0].PictureUrl, Is.EqualTo("https://img.test/2.jpg"));
            Assert.That(graph.Links.Select(x => (x.FromId, x.ToId)), Is.EquivalentTo(new[] { (1L, 2L), (1L, 3L), (2L, 3L), (2L, 4L) }));
        }

        [Test]
        public async Task GetArtistGraph_ByDeezerId_ShouldStartFromThatArtist()
        {
            // Act
            var result = await _artistGraphService.GetArtistGraph(null, 1);

            // Assert
            Assert.That(result.Value!.Centre.Name, Is.EqualTo("Ada Wren"));
            _deezerClient.Verify(x => x.SearchArtists(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task GetArtistGraph_ShouldMarkArtistsInTheLibrary()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetArtists(It.IsAny<NavidromeCredentials>())).ReturnsAsync(
            [
                new NavidromeArtist { Id = "ar-1", Name = "Ada Wren", AlbumCount = 2 },
                new NavidromeArtist { Id = "ar-3", Name = "mara lune", AlbumCount = 1 }
            ]);

            // Act
            var result = await _artistGraphService.GetArtistGraph("Ada Wren", null);

            // Assert
            Assert.That(result.Value!.Centre.LibraryArtist!.Id, Is.EqualTo("ar-1"));
            Assert.That(result.Value.Artists.Select(x => x.LibraryArtist?.Id), Is.EqualTo(new[] { null, "ar-3", null }));
        }

        [Test]
        public async Task GetArtistGraph_ShouldCacheTheGraphButNotTheLibraryMarks()
        {
            // Arrange
            await _artistGraphService.GetArtistGraph(null, 1);
            _navidromeClient.Setup(x => x.GetArtists(It.IsAny<NavidromeCredentials>())).ReturnsAsync([new NavidromeArtist { Id = "ar-2", Name = "Cinder Coast" }]);

            // Act
            var result = await _artistGraphService.GetArtistGraph(null, 1);

            // Assert
            _deezerClient.Verify(x => x.GetRelatedArtists(1, It.IsAny<int>()), Times.Once);
            Assert.That(result.Value!.Artists[0].LibraryArtist!.Id, Is.EqualTo("ar-2"));
        }

        [Test]
        public async Task GetArtistGraph_WhenDeezerIsNotSetUp_ShouldFail()
        {
            // Arrange
            var service = CreateService(MockFactory.CreateDeezerClient(isConfigured: false));

            // Act
            var result = await service.GetArtistGraph("Ada Wren", null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("The artist graph isn't set up on this server"));
        }

        [Test]
        public async Task GetArtistGraph_WithNoArtist_ShouldFail()
        {
            // Act
            var result = await _artistGraphService.GetArtistGraph("  ", null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Choose an artist to start from"));
        }

        [Test]
        public async Task GetArtistGraph_WhenDeezerDoesNotKnowTheName_ShouldReturnNotFound()
        {
            // Act
            var result = await _artistGraphService.GetArtistGraph(" Nobody At All ", null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Deezer doesn't know Nobody At All"));
        }

        [Test]
        public async Task GetArtistGraph_WhenTheDeezerIdIsUnknown_ShouldReturnNotFound()
        {
            // Act
            var result = await _artistGraphService.GetArtistGraph(null, 999);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Artist not found"));
        }

        [Test]
        public async Task GetArtistGraph_WhenTheArtistHasNoRelatedArtists_ShouldReturnJustTheCentre()
        {
            // Arrange
            _deezerClient.Setup(x => x.GetArtist(5)).ReturnsAsync(Artist(5, "Loner"));
            _deezerClient.Setup(x => x.GetRelatedArtists(5, It.IsAny<int>())).ReturnsAsync((DeezerArtist[]?)null);

            // Act
            var result = await _artistGraphService.GetArtistGraph(null, 5);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value!.Artists, Is.Empty);
            Assert.That(result.Value.Links, Is.Empty);
        }

        [Test]
        public async Task GetArtistGraph_WhenDeezerIsUnreachable_ShouldThrow()
        {
            // Arrange
            _deezerClient.Setup(x => x.GetArtist(1)).ThrowsAsync(new ExternalServiceException("Could not reach Deezer (artist)"));

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _artistGraphService.GetArtistGraph(null, 1));
        }
    }
}
