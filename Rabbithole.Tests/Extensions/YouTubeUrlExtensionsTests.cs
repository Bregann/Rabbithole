using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class YouTubeUrlExtensionsTests
    {
        [TestCase("https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
        [TestCase("https://youtube.com/watch?v=dQw4w9WgXcQ&list=PL123")]
        [TestCase("https://m.youtube.com/watch?v=dQw4w9WgXcQ")]
        [TestCase("https://music.youtube.com/watch?v=dQw4w9WgXcQ")]
        [TestCase("https://music.youtube.com/playlist?list=OLAK5uy_abc")]
        [TestCase("https://youtu.be/dQw4w9WgXcQ")]
        [TestCase("  https://youtu.be/dQw4w9WgXcQ  ")]
        [TestCase("http://www.youtube.com/watch?v=dQw4w9WgXcQ")]
        public void IsYouTubeUrl_ForYouTubeLinks_ShouldBeTrue(string url)
        {
            // Act & Assert
            Assert.That(url.IsYouTubeUrl(), Is.True);
        }

        [TestCase("https://vimeo.com/123")]
        [TestCase("https://youtube.com.evil.example/watch?v=1")]
        [TestCase("https://notyoutube.com/watch?v=1")]
        [TestCase("http://192.168.1.20:8686/api")]
        [TestCase("https://www.youtube.com:8443/watch?v=1")]
        [TestCase("https://user:pass@www.youtube.com/watch?v=1")]
        [TestCase("file:///etc/passwd")]
        [TestCase("ytsearch:harbour lights")]
        [TestCase("--exec=rm -rf /")]
        [TestCase("")]
        [TestCase(null)]
        public void IsYouTubeUrl_ForAnythingElse_ShouldBeFalse(string? url)
        {
            // Act & Assert
            Assert.That(url.IsYouTubeUrl(), Is.False);
        }
    }
}
