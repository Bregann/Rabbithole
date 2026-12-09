using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class AudioFileExtensionsTests
    {
        [TestCase("book.mp3", "audio/mpeg")]
        [TestCase("BOOK.M4B", "audio/mp4")]
        [TestCase("part.m4a", "audio/mp4")]
        [TestCase("part.opus", "audio/ogg")]
        [TestCase("part.flac", "audio/flac")]
        [TestCase("part.wav", "audio/wav")]
        public void ToAudioContentType_ShouldNameTheFilesType(string path, string expected)
        {
            // Assert
            Assert.That(path.IsAudioFile(), Is.True);
            Assert.That(path.ToAudioContentType(), Is.EqualTo(expected));
        }

        [TestCase("notes.txt")]
        [TestCase("cover.jpg")]
        [TestCase("noextension")]
        public void IsAudioFile_ForOtherFiles_ShouldBeFalse(string path)
        {
            // Assert
            Assert.That(path.IsAudioFile(), Is.False);
            Assert.That(path.ToAudioContentType(), Is.EqualTo("application/octet-stream"));
        }

        [TestCase("cover.jpg", true, true)]
        [TestCase("Folder.PNG", true, true)]
        [TestCase("front.webp", true, true)]
        [TestCase("poster.jpeg", true, true)]
        [TestCase("scan.jpg", true, false)]
        [TestCase("cover.txt", false, false)]
        public void ImageNames_ShouldBeRecognised(string path, bool isImage, bool isCoverName)
        {
            // Assert
            Assert.That(path.IsImageFile(), Is.EqualTo(isImage));
            Assert.That(path.IsCoverImageName(), Is.EqualTo(isCoverName));
        }
    }
}
