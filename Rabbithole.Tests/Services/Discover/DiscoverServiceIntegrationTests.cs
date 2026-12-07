using Moq;
using Rabbithole.Domain.DTOs.ListenBrainz;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.ListenBrainz;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Services.Discover;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Discover
{
    [TestFixture]
    public class DiscoverServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<IListenBrainzClient> _listenBrainzClient = null!;
        private Mock<INavidromeClient> _navidromeClient = null!;
        private DiscoverService _discoverService = null!;

        protected override async Task CustomSetUp()
        {
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext, listenBrainzUsername: "rob");
            _listenBrainzClient = MockFactory.CreateListenBrainzClient();
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _discoverService = new DiscoverService(DbContext, _listenBrainzClient.Object, _navidromeClient.Object, MockFactory.CreateCurrentUserHelper(user.Id).Object);
        }

        private static ListenBrainzPlaylist Playlist(string id, string name, string kind, DateTime date) => new()
        {
            Title = $"{name} for rob, week of {date:yyyy-MM-dd ddd}",
            Date = date,
            Identifier = $"https://listenbrainz.org/playlist/{id}",
            Extension = new ListenBrainzPlaylistExtensions
            {
                Playlist = new ListenBrainzPlaylistExtension
                {
                    CreatedFor = "rob",
                    AdditionalMetadata = new ListenBrainzPlaylistMetadata { AlgorithmMetadata = new ListenBrainzAlgorithmMetadata { SourcePatch = kind } }
                }
            }
        };

        [Test]
        public async Task GetDiscover_WhenNotLinked_ShouldReturnEmptyWithoutAskingListenBrainz()
        {
            // Arrange
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "unlinked");
            var service = new DiscoverService(DbContext, _listenBrainzClient.Object, _navidromeClient.Object, MockFactory.CreateCurrentUserHelper(user.Id).Object);

            // Act
            var result = await service.GetDiscover();

            // Assert
            Assert.That(result.ListenBrainzUsername, Is.Null);
            Assert.That(result.MadeForYou, Is.Empty);
            Assert.That(result.TopArtists, Is.Empty);
            _listenBrainzClient.VerifyNoOtherCalls();
        }

        [Test]
        public async Task GetDiscover_ShouldKeepTheNewestOfEachKindWithTheWeeklyOnesFirst()
        {
            // Arrange
            var monday = new DateTime(2026, 11, 30, 6, 0, 0, DateTimeKind.Utc);
            _listenBrainzClient.Setup(x => x.GetCreatedForPlaylists("rob", 25)).ReturnsAsync(
            [
                Playlist("daily", "Daily Jams", "daily-jams", monday.AddDays(6)),
                Playlist("top-2025", "Top Discoveries of 2025", "top-discoveries-of-2025", monday.AddDays(-280)),
                Playlist("explore-new", "Weekly Exploration", "weekly-exploration", monday),
                Playlist("jams", "Weekly Jams", "weekly-jams", monday),
                Playlist("explore-old", "Weekly Exploration", "weekly-exploration", monday.AddDays(-7)),
                Playlist("missed-2025", "Top Missed Recordings of 2025", "top-missed-recordings-of-2025", monday.AddDays(-279))
            ]);

            // Act
            var result = await _discoverService.GetDiscover();

            // Assert
            Assert.That(result.ListenBrainzUsername, Is.EqualTo("rob"));
            Assert.That(result.MadeForYou.Select(x => x.Id), Is.EqualTo(new[] { "explore-new", "jams", "daily", "missed-2025", "top-2025" }));
            Assert.That(result.MadeForYou[0].Name, Is.EqualTo("Weekly Exploration"));
            Assert.That(result.MadeForYou[0].Kind, Is.EqualTo("weekly-exploration"));
            Assert.That(result.MadeForYou[0].CreatedAt, Is.EqualTo(monday));
        }

        [Test]
        public async Task GetDiscover_ShouldPairTopArtistsWithTheLibrary()
        {
            // Arrange
            _listenBrainzClient.Setup(x => x.GetTopArtists("rob", ListenBrainzStatsRange.Month, 12)).ReturnsAsync(
            [
                new ListenBrainzArtistStat { ArtistName = "Lowlands", ListenCount = 142 },
                new ListenBrainzArtistStat { ArtistName = "Cinder Coast", ListenCount = 96 }
            ]);
            _navidromeClient.Setup(x => x.GetArtists(It.IsAny<NavidromeCredentials>())).ReturnsAsync(
            [
                new NavidromeArtist { Id = "ar-1", Name = "The Lowlands", CoverArt = "al-1", AlbumCount = 2 }
            ]);

            // Act
            var result = await _discoverService.GetDiscover();

            // Assert
            Assert.That(result.TopArtists.Select(x => x.Name), Is.EqualTo(new[] { "Lowlands", "Cinder Coast" }));
            Assert.That(result.TopArtists[0].ListenCount, Is.EqualTo(142));
            Assert.That(result.TopArtists[0].LibraryArtist?.Id, Is.EqualTo("ar-1"));
            Assert.That(result.TopArtists[0].LibraryArtist?.Name, Is.EqualTo("The Lowlands"));
            Assert.That(result.TopArtists[1].LibraryArtist, Is.Null);
        }

        [Test]
        public async Task GetDiscover_WithoutTopArtists_ShouldNotLoadTheLibrary()
        {
            // Arrange
            _listenBrainzClient.Setup(x => x.GetTopArtists("rob", ListenBrainzStatsRange.Month, 12)).ReturnsAsync([]);

            // Act
            var result = await _discoverService.GetDiscover();

            // Assert
            Assert.That(result.TopArtists, Is.Empty);
            _navidromeClient.Verify(x => x.GetArtists(It.IsAny<NavidromeCredentials>()), Times.Never);
        }

        [Test]
        public async Task GetDiscover_WhenTheListenBrainzAccountIsGone_ShouldReturnEmptyLists()
        {
            // Arrange
            _listenBrainzClient.Setup(x => x.GetCreatedForPlaylists("rob", 25)).ReturnsAsync((ListenBrainzPlaylist[]?)null);
            _listenBrainzClient.Setup(x => x.GetTopArtists("rob", ListenBrainzStatsRange.Month, 12)).ReturnsAsync((ListenBrainzArtistStat[]?)null);

            // Act
            var result = await _discoverService.GetDiscover();

            // Assert
            Assert.That(result.ListenBrainzUsername, Is.EqualTo("rob"));
            Assert.That(result.MadeForYou, Is.Empty);
            Assert.That(result.TopArtists, Is.Empty);
        }

        [Test]
        public async Task GetDiscover_WhenListenBrainzIsUnreachable_ShouldThrowExternalServiceException()
        {
            // Arrange
            _listenBrainzClient.Setup(x => x.GetCreatedForPlaylists("rob", 25)).ThrowsAsync(new ExternalServiceException("Could not reach ListenBrainz"));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(_discoverService.GetDiscover);
        }
    }
}
