using Rabbithole.Domain.MockYtDlp;

namespace Rabbithole.Tests.MockYtDlp
{
    [TestFixture]
    public class MockYtDlpClientTests
    {
        private readonly MockYtDlpClient _client = new();

        [Test]
        public async Task GetInfo_ShouldTreatLinksAsVideosOrPlaylists()
        {
            // Act
            var video = await _client.GetInfo("https://www.youtube.com/watch?v=abc");
            var playlist = await _client.GetInfo("https://www.youtube.com/playlist?list=abc");

            // Assert
            Assert.That(_client.IsConfigured, Is.True);
            Assert.That(video!.Type, Is.EqualTo("video"));
            Assert.That(playlist!.Type, Is.EqualTo("playlist"));
            Assert.That(playlist.Entries, Has.Length.EqualTo(3));
        }

        [Test]
        public async Task GetInfo_ForAnUnavailableLink_ShouldReturnNull()
        {
            // Act & Assert
            Assert.That(await _client.GetInfo("https://www.youtube.com/watch?v=unavailable"), Is.Null);
        }

        [Test]
        public async Task Download_ShouldReportProgressUpToTheEnd()
        {
            // Arrange
            List<double> progress = [];

            // Act
            var result = await _client.Download("https://www.youtube.com/watch?v=abc", 1, progress.Add);

            // Assert
            Assert.That(result.SavedCount, Is.EqualTo(1));
            Assert.That(result.Error, Is.Null);
            Assert.That(progress, Is.Ordered);
            Assert.That(progress[^1], Is.EqualTo(1));
        }

        [Test]
        public async Task Download_ForAFailingLink_ShouldFailHalfWay()
        {
            // Act
            var result = await _client.Download("https://www.youtube.com/watch?v=fail", 1, _ => { });

            // Assert
            Assert.That(result.SavedCount, Is.EqualTo(0));
            Assert.That(result.Error, Is.Not.Null);
        }
    }
}
