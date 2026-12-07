using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.MockLrclib;
using Rabbithole.Domain.MockNavidrome;

namespace Rabbithole.Tests.MockLrclib
{
    [TestFixture]
    public class MockLrclibClientTests
    {
        private MockLrclibClient _client = null!;

        [SetUp]
        public void SetUp()
        {
            _client = new MockLrclibClient();
        }

        [Test]
        public async Task GetLyrics_ForASongItKnows_ShouldReturnLrcThatParses()
        {
            // Act
            var track = await _client.GetLyrics("Juno Grey", "After Hours", "After Hours Radio", DurationOf("After Hours"));

            // Assert
            Assert.That(track, Is.Not.Null);
            Assert.That(track!.Instrumental, Is.False);
            var lines = track.SyncedLyrics!.ParseLrc();
            Assert.That(lines, Is.Not.Empty);
            Assert.That(lines.Select(x => x.Text), Has.Some.Contains("After Hours"));
        }

        [Test]
        public async Task GetLyrics_ForAnInstrumental_ShouldSaySo()
        {
            // Act
            var track = await _client.GetLyrics("Neon Orchard", "Photosynthesis", "Static Bloom", DurationOf("Photosynthesis"));

            // Assert
            Assert.That(track, Is.Not.Null);
            Assert.That(track!.Instrumental, Is.True);
            Assert.That(track.SyncedLyrics, Is.Null);
        }

        [Test]
        public async Task GetLyrics_ForASongOnlyNavidromeHasLyricsFor_ShouldReturnNull()
        {
            // Act
            var track = await _client.GetLyrics("The Lowlands", "Harbour Lights", "Paper Moons", DurationOf("Harbour Lights"));

            // Assert
            Assert.That(track, Is.Null);
        }

        [Test]
        public async Task GetLyrics_WhenTheLengthIsWrong_ShouldReturnNull()
        {
            // Act
            var track = await _client.GetLyrics("Juno Grey", "After Hours", "After Hours Radio", DurationOf("After Hours") + 30);

            // Assert
            Assert.That(track, Is.Null);
        }

        [Test]
        public async Task GetLyrics_ForAnUnknownSong_ShouldReturnNull()
        {
            // Act
            var track = await _client.GetLyrics("Nobody", "Nothing", "Nowhere", 200);

            // Assert
            Assert.That(track, Is.Null);
        }

        private static int DurationOf(string title) => new MockLibraryData().Songs.First(x => x.Title == title).Duration;
    }
}
