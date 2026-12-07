using Rabbithole.Domain.MockAudioMuse;

namespace Rabbithole.Tests.MockAudioMuse
{
    [TestFixture]
    public class MockAudioMuseClientTests
    {
        private MockAudioMuseClient _client = null!;

        [SetUp]
        public void SetUp()
        {
            _client = new MockAudioMuseClient();
        }

        [Test]
        public async Task GetSimilarTracks_ShouldGiveCloserSongsFirstAndNeverTheSongItself()
        {
            // Act
            var result = await _client.GetSimilarTracks("al-1-tr-1", 12);

            // Assert
            Assert.That(result, Has.Length.EqualTo(12));
            Assert.That(result!.Select(x => x.ItemId), Has.None.EqualTo("al-1-tr-1"));
            Assert.That(result.Select(x => x.Distance), Is.Ordered);
        }

        [Test]
        public async Task GetSimilarTracks_ShouldGiveNoArtistMoreThanThreeSongs()
        {
            // Act
            var result = await _client.GetSimilarTracks("al-1-tr-1", 20);

            // Assert
            Assert.That(result!.GroupBy(x => x.Author).Max(x => x.Count()), Is.LessThanOrEqualTo(3));
        }

        [Test]
        public async Task GetSimilarTracks_ShouldStayTheSameEachTime()
        {
            // Act
            var first = await _client.GetSimilarTracks("al-7-tr-4", 10);
            var second = await new MockAudioMuseClient().GetSimilarTracks("al-7-tr-4", 10);

            // Assert
            Assert.That(second!.Select(x => x.ItemId), Is.EqualTo(first!.Select(x => x.ItemId)));
        }

        [Test]
        public async Task GetSimilarTracks_ForTheNewestAlbum_ShouldReturnNullAsItIsNotAnalysedYet()
        {
            // Act
            var newest = await _client.GetSimilarTracks("al-3-tr-1", 10);
            var others = await _client.GetSimilarTracks("al-1-tr-1", 50);

            // Assert
            Assert.That(newest, Is.Null);
            Assert.That(others!.Select(x => x.ItemId), Has.None.StartsWith("al-3-"));
        }

        [Test]
        public async Task GetSimilarTracks_ForAnUnknownSong_ShouldReturnNull()
        {
            // Act
            var result = await _client.GetSimilarTracks("nope", 10);

            // Assert
            Assert.That(result, Is.Null);
        }
    }
}
