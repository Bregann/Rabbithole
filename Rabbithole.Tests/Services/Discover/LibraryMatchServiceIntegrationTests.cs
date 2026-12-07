using Moq;
using Rabbithole.Domain.DTOs.Discover;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Services.Discover;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Discover
{
    [TestFixture]
    public class LibraryMatchServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private LibraryMatchService _libraryMatchService = null!;
        private List<string> _searches = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _libraryMatchService = new LibraryMatchService(_navidromeClient.Object, MockFactory.CreateCurrentUserHelper().Object);
            _searches = [];
        }

        /// <summary>A library behind a search that works like Navidrome's: every word in the title, artist or album</summary>
        private void SetUpLibrary(params NavidromeSong[] songs)
        {
            _navidromeClient
                .Setup(x => x.Search(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), 0, 0, 20))
                .ReturnsAsync((NavidromeCredentials _, string query, int _, int _, int _) =>
                {
                    lock (_searches)
                    {
                        _searches.Add(query);
                    }

                    var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    return new NavidromeSearchResult
                    {
                        Song = [.. songs.Where(song => words.All(word => $"{song.Title} {song.Artist} {song.Album}".Contains(word, StringComparison.OrdinalIgnoreCase)))]
                    };
                });
        }

        private static NavidromeSong Song(string id, string title, string artist, string? musicBrainzId = null) =>
            new() { Id = id, Title = title, Artist = artist, Album = "Album", MusicBrainzId = musicBrainzId };

        private static SongMatchQuery Query(string title, string artist, string? recordingMbid = null, params string[] artistNames) => new()
        {
            Title = title,
            ArtistCredit = artist,
            ArtistNames = artistNames.Length > 0 ? artistNames : [artist],
            RecordingMbid = recordingMbid
        };

        [Test]
        public async Task MatchSongs_WhenTitleAndArtistAreTheSame_ShouldMatch()
        {
            // Arrange
            SetUpLibrary(Song("s-1", "Harbour Lights", "The Lowlands"));

            // Act
            var result = await _libraryMatchService.MatchSongs([Query("Harbour Lights", "The Lowlands")]);

            // Assert
            Assert.That(result.Single()?.Id, Is.EqualTo("s-1"));
            Assert.That(_searches, Is.EqualTo(new[] { "The Lowlands Harbour Lights" }));
        }

        [Test]
        public async Task MatchSongs_WhenOnlySpellingAndLabelsDiffer_ShouldMatch()
        {
            // Arrange
            SetUpLibrary(Song("s-1", "Weightless", "Kestrel & Vine"), Song("s-2", "Northern Line", "The Tall Pines"));

            // Act
            var result = await _libraryMatchService.MatchSongs([Query("Weightless", "Kestrel and Vine"), Query("Northern Line - 2024 Remaster", "Tall Pines")]);

            // Assert
            Assert.That(result.Select(x => x?.Id), Is.EqualTo(new[] { "s-1", "s-2" }));
        }

        [Test]
        public async Task MatchSongs_WhenOnlyTheMainArtistIsInTheLibrary_ShouldMatch()
        {
            // Arrange
            SetUpLibrary(Song("s-1", "You Make It Easy", "Air"));

            // Act
            var result = await _libraryMatchService.MatchSongs([Query("You Make It Easy", "Air & Beth Hirsch", null, "Air", "Beth Hirsch")]);

            // Assert
            Assert.That(result.Single()?.Id, Is.EqualTo("s-1"));
        }

        [Test]
        public async Task MatchSongs_WhenTitleHasAFeaturedArtist_ShouldSearchWithoutIt()
        {
            // Arrange
            SetUpLibrary(Song("s-1", "Quiet Engine", "The Lowlands"));

            // Act
            var result = await _libraryMatchService.MatchSongs([Query("Quiet Engine (feat. Juno Grey)", "The Lowlands feat. Juno Grey", null, "The Lowlands", "Juno Grey")]);

            // Assert
            Assert.That(result.Single()?.Id, Is.EqualTo("s-1"));
            Assert.That(_searches.First(), Is.EqualTo("The Lowlands Quiet Engine"));
        }

        [Test]
        public async Task MatchSongs_WhenTheLibrarySpellsTheArtistDifferently_ShouldFallBackToTheTitle()
        {
            // Arrange
            SetUpLibrary(Song("s-1", "Glasshouse", "Ödessa Fox feat. Juno Grey"));

            // Act
            var result = await _libraryMatchService.MatchSongs([Query("Glasshouse", "Odessa Fox")]);

            // Assert
            Assert.That(result.Single()?.Id, Is.EqualTo("s-1"));
            Assert.That(_searches, Is.EqualTo(new[] { "Odessa Fox Glasshouse", "Glasshouse" }));
        }

        [Test]
        public async Task MatchSongs_WhenTaggedWithTheRecordingId_ShouldPreferThatSong()
        {
            // Arrange
            SetUpLibrary(
                Song("s-1", "Frequency", "Juno Grey"),
                Song("s-2", "Frequency", "Juno Grey", "e90c1bf2-5c89-46f1-9f86-bcd5782bd35c"));

            // Act
            var result = await _libraryMatchService.MatchSongs([Query("Frequency", "Juno Grey", "E90C1BF2-5C89-46F1-9F86-BCD5782BD35C")]);

            // Assert
            Assert.That(result.Single()?.Id, Is.EqualTo("s-2"));
        }

        [Test]
        public async Task MatchSongs_WhenOnlyAnotherArtistHasTheTitle_ShouldNotMatch()
        {
            // Arrange
            SetUpLibrary(Song("s-1", "Frequency", "Someone Else"));

            // Act
            var result = await _libraryMatchService.MatchSongs([Query("Frequency", "Juno Grey")]);

            // Assert
            Assert.That(result.Single(), Is.Null);
            Assert.That(_searches, Is.EqualTo(new[] { "Juno Grey Frequency", "Frequency" }));
        }

        [Test]
        public async Task MatchSongs_WhenOnlyADifferentRecordingIsInTheLibrary_ShouldNotMatch()
        {
            // Arrange
            SetUpLibrary(Song("s-1", "Overgrown (Remix)", "Neon Orchard"));

            // Act
            var result = await _libraryMatchService.MatchSongs([Query("Overgrown", "Neon Orchard")]);

            // Assert
            Assert.That(result.Single(), Is.Null);
        }

        [Test]
        public async Task MatchSongs_ShouldKeepTheQueriesOrder()
        {
            // Arrange
            SetUpLibrary(Song("s-1", "Tidewater", "Marlow Pike"), Song("s-2", "Half Light", "Ada Wren"));

            // Act
            var result = await _libraryMatchService.MatchSongs(
            [
                Query("Half Light", "Ada Wren"),
                Query("Copper Wire", "The Hollow Sound"),
                Query("Tidewater", "Marlow Pike")
            ]);

            // Assert
            Assert.That(result.Select(x => x?.Id), Is.EqualTo(new[] { "s-2", null, "s-1" }));
        }

        [Test]
        public async Task MatchSongs_WithNothingToMatch_ShouldReturnEmpty()
        {
            // Act
            var result = await _libraryMatchService.MatchSongs([]);

            // Assert
            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task MatchSongs_WhenNavidromeIsUnreachable_ShouldThrowExternalServiceException()
        {
            // Arrange
            _navidromeClient
                .Setup(x => x.Search(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), 0, 0, 20))
                .ThrowsAsync(new ExternalServiceException("Could not reach Navidrome"));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _libraryMatchService.MatchSongs([Query("Tidewater", "Marlow Pike")]));
        }
    }
}
