using Moq;
using Rabbithole.Domain.DTOs.ListenBrainz;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.ListenBrainz;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Discover;
using Rabbithole.Domain.Services.Feedback;
using Rabbithole.Tests.Infrastructure;
using System.Text.Json;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Discover
{
    [TestFixture]
    public class MadeForYouServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private const string PlaylistId = "09cd0ad2-b87e-4dab-a4e9-f73ca97c39ae";

        private Mock<IListenBrainzClient> _listenBrainzClient = null!;
        private Mock<INavidromeClient> _navidromeClient = null!;
        private MadeForYouService _madeForYouService = null!;

        protected override async Task CustomSetUp()
        {
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext, listenBrainzUsername: "Rob");
            _listenBrainzClient = MockFactory.CreateListenBrainzClient();
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _navidromeClient
                .Setup(x => x.Search(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), 0, 0, 20))
                .ReturnsAsync(new NavidromeSearchResult());
            _madeForYouService = CreateService(user.Id);
        }

        private MadeForYouService CreateService(int userId)
        {
            var currentUserHelper = MockFactory.CreateCurrentUserHelper(userId).Object;
            var libraryMatchService = new LibraryMatchService(_navidromeClient.Object, currentUserHelper);
            return new MadeForYouService(DbContext, _listenBrainzClient.Object, libraryMatchService, new BlocklistService(DbContext, currentUserHelper), currentUserHelper);
        }

        private void SetUpPlaylist(string createdFor, params ListenBrainzTrack[] tracks)
        {
            _listenBrainzClient.Setup(x => x.GetPlaylist(PlaylistId)).ReturnsAsync(new ListenBrainzPlaylist
            {
                Title = $"Weekly Exploration for {createdFor}, week of 2026-11-30 Mon",
                Annotation = "<p>New music for you.</p>",
                Date = new DateTime(2026, 11, 30, 6, 0, 0, DateTimeKind.Utc),
                Identifier = $"https://listenbrainz.org/playlist/{PlaylistId}",
                Extension = new ListenBrainzPlaylistExtensions
                {
                    Playlist = new ListenBrainzPlaylistExtension
                    {
                        CreatedFor = createdFor,
                        AdditionalMetadata = new ListenBrainzPlaylistMetadata { AlgorithmMetadata = new ListenBrainzAlgorithmMetadata { SourcePatch = "weekly-exploration" } }
                    }
                },
                Track = tracks
            });
        }

        private static ListenBrainzTrack Track(string title, string artist, string album, int durationMs) => new()
        {
            Title = title,
            Creator = artist,
            Album = album,
            Duration = durationMs,
            Identifier = JsonSerializer.SerializeToElement(new[] { "https://musicbrainz.org/recording/579dac4e-abc2-4ffb-b85a-4c22f4f7ac47" })
        };

        [Test]
        public async Task GetMadeForYouPlaylist_ShouldListEverySongAndMatchTheOnesInTheLibrary()
        {
            // Arrange
            SetUpPlaylist("rob",
                Track("Copper Wire", "The Hollow Sound", "Copper Wire", 198400),
                Track("Sea Glass", "Ada Wren", "Glass Harbour", 214000));
            _navidromeClient
                .Setup(x => x.Search(It.IsAny<NavidromeCredentials>(), "Ada Wren Sea Glass", 0, 0, 20))
                .ReturnsAsync(new NavidromeSearchResult { Song = [new NavidromeSong { Id = "s-9", Title = "Sea Glass", Artist = "Ada Wren", Album = "Glass Harbour", Duration = 214 }] });

            // Act
            var result = await _madeForYouService.GetMadeForYouPlaylist(PlaylistId);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Id, Is.EqualTo(PlaylistId));
            Assert.That(result.Value.Name, Is.EqualTo("Weekly Exploration"));
            Assert.That(result.Value.Kind, Is.EqualTo("weekly-exploration"));
            Assert.That(result.Value.Description, Is.EqualTo("New music for you."));
            Assert.That(result.Value.Songs.Select(x => x.Title), Is.EqualTo(new[] { "Copper Wire", "Sea Glass" }));
            Assert.That(result.Value.Songs[0].ArtistName, Is.EqualTo("The Hollow Sound"));
            Assert.That(result.Value.Songs[0].DurationSeconds, Is.EqualTo(198));
            Assert.That(result.Value.Songs[0].LibrarySong, Is.Null);
            Assert.That(result.Value.Songs[1].LibrarySong?.Id, Is.EqualTo("s-9"));
        }

        [Test]
        public async Task GetMadeForYouPlaylist_ShouldLeaveOutSongsMarkedNotForMe()
        {
            // Arrange
            var userId = DbContext.Users.Single().Id;
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, userId, BlockedItemKind.Artist, "ar-1", "The Hollow Sound");
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, userId, BlockedItemKind.Song, "s-9", "Sea Glass", "Ada Wren");
            SetUpPlaylist("rob",
                Track("Copper Wire", "The Hollow Sound", "Copper Wire", 198400),
                Track("Sea Glass", "Ada Wren", "Glass Harbour", 214000),
                Track("Keeper", "Juno Grey", "Lanterns", 180000));
            _navidromeClient
                .Setup(x => x.Search(It.IsAny<NavidromeCredentials>(), "Ada Wren Sea Glass", 0, 0, 20))
                .ReturnsAsync(new NavidromeSearchResult { Song = [new NavidromeSong { Id = "s-9", Title = "Sea Glass", Artist = "Ada Wren", Album = "Glass Harbour", Duration = 214 }] });

            // Act
            var result = await _madeForYouService.GetMadeForYouPlaylist(PlaylistId);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Songs.Select(x => x.Title), Is.EqualTo(new[] { "Keeper" }));
        }

        [Test]
        public async Task GetMadeForYouPlaylist_WhenIdIsNotAListenBrainzId_ShouldReturnNotFoundWithoutAskingListenBrainz()
        {
            // Act
            var result = await _madeForYouService.GetMadeForYouPlaylist("../user/rob");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Playlist not found"));
            _listenBrainzClient.VerifyNoOtherCalls();
        }

        [Test]
        public async Task GetMadeForYouPlaylist_WhenNotLinked_ShouldReturnBadRequest()
        {
            // Arrange
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "unlinked");
            var service = CreateService(user.Id);

            // Act
            var result = await service.GetMadeForYouPlaylist(PlaylistId);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Link your ListenBrainz account in Settings first"));
        }

        [Test]
        public async Task GetMadeForYouPlaylist_WhenPlaylistMissing_ShouldReturnNotFound()
        {
            // Arrange
            _listenBrainzClient.Setup(x => x.GetPlaylist(PlaylistId)).ReturnsAsync((ListenBrainzPlaylist?)null);

            // Act
            var result = await _madeForYouService.GetMadeForYouPlaylist(PlaylistId);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Playlist not found"));
        }

        [Test]
        public async Task GetMadeForYouPlaylist_WhenMadeForSomeoneElse_ShouldReturnNotFound()
        {
            // Arrange
            SetUpPlaylist("someone_else", Track("Sea Glass", "Ada Wren", "Glass Harbour", 214000));

            // Act
            var result = await _madeForYouService.GetMadeForYouPlaylist(PlaylistId);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Playlist not found"));
            _navidromeClient.VerifyNoOtherCalls();
        }

        [Test]
        public async Task GetMadeForYouPlaylist_WhenListenBrainzIsUnreachable_ShouldThrowExternalServiceException()
        {
            // Arrange
            _listenBrainzClient.Setup(x => x.GetPlaylist(PlaylistId)).ThrowsAsync(new ExternalServiceException("Could not reach ListenBrainz"));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _madeForYouService.GetMadeForYouPlaylist(PlaylistId));
        }
    }
}
