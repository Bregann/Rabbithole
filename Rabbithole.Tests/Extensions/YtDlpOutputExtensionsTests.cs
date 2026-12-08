using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class YtDlpOutputExtensionsTests
    {
        [TestCase("[rabbithole-progress] 500 1000 NA NA", 0.5)]
        [TestCase("[rabbithole-progress] 1000 1000 NA NA", 1.0)]
        [TestCase("[rabbithole-progress] 250 1000 2 4", 0.3125)]
        [TestCase("[rabbithole-progress] 0 NA 3 4", 0.5)]
        [TestCase("[rabbithole-progress] 2000 1000 1 1", 1.0)]
        [TestCase("[rabbithole-progress] 512.5 1025 1 2", 0.25)]
        public void ParseProgress_ShouldGiveHowFarThroughTheWholeDownload(string line, double expected)
        {
            // Act
            var progress = line.ParseProgress();

            // Assert
            Assert.That(progress, Is.EqualTo(expected).Within(0.0001));
        }

        [TestCase("[download]  45.2% of 3.40MiB")]
        [TestCase("[rabbithole-progress] 1 2 3")]
        [TestCase("[rabbithole-progress] 1 2 0 0")]
        [TestCase("[rabbithole-saved] /youtube/Harbour Lights.m4a")]
        public void ParseProgress_ForOtherLines_ShouldBeNull(string line)
        {
            // Act & Assert
            Assert.That(line.ParseProgress(), Is.Null);
        }

        [Test]
        public void IsSavedLine_ShouldOnlyMatchSavedFiles()
        {
            // Act & Assert
            Assert.That("[rabbithole-saved] /youtube/Harbour Lights.m4a".IsSavedLine(), Is.True);
            Assert.That("[rabbithole-progress] 1 2 NA NA".IsSavedLine(), Is.False);
        }

        [Test]
        public void FirstError_ShouldDropThePrefixAndTheVideoId()
        {
            // Arrange
            const string error = "WARNING: something\nERROR: [youtube] testVideo01: Video unavailable. This video is private\nERROR: second";

            // Act & Assert
            Assert.That(error.FirstError(), Is.EqualTo("Video unavailable. This video is private"));
        }

        [Test]
        public void FirstError_WithoutAnExtractorPrefix_ShouldKeepTheMessage()
        {
            // Act & Assert
            Assert.That("ERROR: Postprocessing: ffprobe and ffmpeg not found".FirstError(), Is.EqualTo("Postprocessing: ffprobe and ffmpeg not found"));
        }

        [Test]
        public void FirstError_WithNoErrors_ShouldBeNull()
        {
            // Act & Assert
            Assert.That("WARNING: only a warning\n".FirstError(), Is.Null);
        }
    }
}
