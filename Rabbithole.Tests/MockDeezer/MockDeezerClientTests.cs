using Rabbithole.Domain.MockDeezer;

namespace Rabbithole.Tests.MockDeezer
{
    [TestFixture]
    public class MockDeezerClientTests
    {
        private MockDeezerClient _client = null!;

        [SetUp]
        public void SetUp()
        {
            _client = new MockDeezerClient();
        }

        [Test]
        public async Task SearchArtists_ShouldPutAnExactMatchFirst()
        {
            // Act
            var result = await _client.SearchArtists("the lowlands", 5);

            // Assert
            Assert.That(result[0].Name, Is.EqualTo("The Lowlands"));
        }

        [Test]
        public async Task GetRelatedArtists_ShouldReturnKnownArtists()
        {
            // Arrange
            var artist = (await _client.SearchArtists("Ada Wren", 1)).Single();

            // Act
            var related = await _client.GetRelatedArtists(artist.Id, 12);

            // Assert
            Assert.That(related!.Select(x => x.Name), Does.Contain("Mara Lune"));
            Assert.That(related!.All(x => x.Id >= MockDeezerData.FirstArtistId), Is.True);
        }

        [Test]
        public async Task GetRelatedArtists_ForAnUnknownArtist_ShouldReturnNull()
        {
            // Act / Assert
            Assert.That(await _client.GetRelatedArtists(1, 12), Is.Null);
            Assert.That(await _client.GetArtist(1), Is.Null);
        }

        [Test]
        public async Task GetTopTracks_ShouldIncludeOneWithoutAPreview()
        {
            // Arrange
            var artist = (await _client.SearchArtists("Cinder Coast", 1)).Single();

            // Act
            var tracks = await _client.GetTopTracks(artist.Id, 8);

            // Assert
            Assert.That(tracks, Is.Not.Empty);
            Assert.That(tracks!.Count(x => string.IsNullOrEmpty(x.Preview)), Is.EqualTo(1));
        }

        [Test]
        public async Task GetPreview_ShouldReturnAShortClipOrNullWithoutOne()
        {
            // Arrange
            var artist = (await _client.SearchArtists("Cinder Coast", 1)).Single();
            var tracks = (await _client.GetTopTracks(artist.Id, 8))!;

            // Act
            var preview = await _client.GetPreview(tracks.First(x => !string.IsNullOrEmpty(x.Preview)).Id);
            var none = await _client.GetPreview(tracks.First(x => string.IsNullOrEmpty(x.Preview)).Id);

            // Assert
            Assert.That(preview!.ContentType, Is.EqualTo("audio/wav"));
            Assert.That(preview.ContentLength, Is.GreaterThan(0));
            Assert.That(none, Is.Null);
            await preview.Content.DisposeAsync();
        }
        [Test]
        public async Task SearchTracks_ShouldFindATopTrackWithItsAlbum()
        {
            // Arrange
            var artist = (await _client.SearchArtists("Ada Wren", 1)).Single();
            var track = (await _client.GetTopTracks(artist.Id, 5))![0];

            // Act
            var result = await _client.SearchTracks("Ada Wren", track.Title, 5);

            // Assert
            Assert.That(result.First().Id, Is.EqualTo(track.Id));
            Assert.That(result.First().Album!.Title, Is.Not.Empty);
        }
    }
}
