using Rabbithole.Domain.DTOs.ListenBrainz;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.MockListenBrainz;
using Rabbithole.Domain.MockNavidrome;
using Rabbithole.Domain.Services.Discover;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.MockListenBrainz
{
    [TestFixture]
    public class MockListenBrainzClientTests
    {
        private MockListenBrainzClient _client = null!;

        [SetUp]
        public void SetUp()
        {
            _client = new MockListenBrainzClient();
        }

        [Test]
        public async Task UserExists_ShouldAcceptAnyUsername()
        {
            // Act & Assert
            Assert.That(await _client.UserExists("anyone"), Is.True);
            Assert.That(await _client.UserExists(" "), Is.False);
        }

        [Test]
        public async Task GetCreatedForPlaylists_ShouldListPlaylistsMadeForTheUserWithoutTracks()
        {
            // Act
            var result = await _client.GetCreatedForPlaylists("ben", 25);

            // Assert
            Assert.That(result!.Select(x => x.GetKind()), Is.EqualTo(new[] { "weekly-exploration", "weekly-jams", "daily-jams", "top-discoveries-of-2025" }));
            Assert.That(result!.All(x => x.GetCreatedFor() == "ben"), Is.True);
            Assert.That(result![0].GetShortName(), Is.EqualTo("Weekly Exploration"));
            Assert.That(result.All(x => x.Track.Length == 0), Is.True);
        }

        [Test]
        public async Task GetPlaylist_ForAListedPlaylist_ShouldReturnItsTracksForTheSameUser()
        {
            // Arrange
            var listed = await _client.GetCreatedForPlaylists("ben", 25);

            // Act
            var result = await _client.GetPlaylist(listed![0].GetId());

            // Assert
            Assert.That(result!.GetCreatedFor(), Is.EqualTo("ben"));
            Assert.That(result!.Track, Is.Not.Empty);
            Assert.That(result.Track[0].GetRecordingMbid(), Is.Not.Null);
        }

        [Test]
        public async Task GetPlaylist_ForAnUnknownId_ShouldReturnNull()
        {
            // Act
            var result = await _client.GetPlaylist("09cd0ad2-b87e-4dab-a4e9-f73ca97c39ae");

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetTopArtists_ShouldReturnUpToCount()
        {
            // Act
            var result = await _client.GetTopArtists("ben", ListenBrainzStatsRange.Month, 3);

            // Assert
            Assert.That(result!.Select(x => x.ArtistName), Is.EqualTo(new[] { "The Lowlands", "Ada Wren", "Cinder Coast" }));
        }

        [Test]
        public async Task GetListens_ShouldReturnUpToCountBeforeTheTimeNewestFirst()
        {
            // Arrange
            var before = DateTime.UtcNow.AddDays(-30);

            // Act
            var result = await _client.GetListens("ben", before, 50);

            // Assert
            Assert.That(result, Has.Length.EqualTo(50));
            var times = result!.Select(x => x.ListenedAt).ToArray();
            Assert.That(times, Is.Ordered.Descending);
            Assert.That(times[0], Is.LessThan(new DateTimeOffset(before).ToUnixTimeSeconds()));
            Assert.That(result!.All(x => x.TrackMetadata!.AdditionalInfo!.DurationMs > 0), Is.True);
        }

        [Test]
        public async Task GetListens_ShouldCoverMoreThanAYearMostlyFromTheMockLibrary()
        {
            // Act
            var result = await _client.GetListens("ben", DateTime.UtcNow.AddDays(1), 100000);

            // Assert
            var oldest = DateTimeOffset.FromUnixTimeSeconds(result!.Min(x => x.ListenedAt)).UtcDateTime;
            Assert.That(oldest, Is.LessThan(DateTime.UtcNow.AddDays(-400)));
            var library = new MockLibraryData().Songs.Select(x => x.Title).ToHashSet();
            var inLibrary = result!.Count(x => library.Contains(x.TrackMetadata!.TrackName!));
            Assert.That(inLibrary, Is.GreaterThan(result!.Length / 2));
        }

        [Test]
        public async Task WeeklyExploration_AgainstTheMockLibrary_ShouldMatchOnlyTheSongsTheLibraryHas()
        {
            // Arrange
            var listed = await _client.GetCreatedForPlaylists("ben", 25);
            var playlist = await _client.GetPlaylist(listed![0].GetId());
            var libraryMatchService = new LibraryMatchService(new MockNavidromeClient(), MockFactory.CreateCurrentUserHelper().Object);

            // Act
            var matches = await libraryMatchService.MatchSongs([.. playlist!.Track.Select(x => x.ToSongMatchQuery())]);

            // Assert
            var matched = playlist.Track.Zip(matches).Where(x => x.Second != null).Select(x => x.First.Title);
            Assert.That(matched, Is.EqualTo(new[] { "Sea Glass", "Weightless", "Pollen Count (2025 Remaster)", "Frequency", "Quiet Engine (feat. Juno Grey)" }));
        }
    }
}
