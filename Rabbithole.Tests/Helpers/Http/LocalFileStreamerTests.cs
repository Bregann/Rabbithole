using Rabbithole.Domain.Helpers.Http;
using Rabbithole.Tests.Infrastructure;

namespace Rabbithole.Tests.Helpers.Http
{
    [TestFixture]
    public class LocalFileStreamerTests
    {
        private TestAudioFolder _folder = null!;
        private string _path = null!;
        private LocalFileStreamer _localFileStreamer = null!;

        [SetUp]
        public void SetUp()
        {
            _folder = new TestAudioFolder();
            _path = _folder.WriteFile("book.mp3", Enumerable.Range(0, 100).Select(x => (byte)x).ToArray());
            _localFileStreamer = new LocalFileStreamer();
        }

        [TearDown]
        public void TearDown()
        {
            _folder.Dispose();
        }

        private static async Task<byte[]> ReadAll(Stream stream)
        {
            using var copy = new MemoryStream();
            await stream.CopyToAsync(copy);
            await stream.DisposeAsync();
            return copy.ToArray();
        }

        [Test]
        public async Task Open_WithNoRange_ShouldServeTheWholeFile()
        {
            // Act
            var result = _localFileStreamer.Open(_path, "audio/mpeg", null);

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(result.ContentLength, Is.EqualTo(100));
            Assert.That(result.IsPartial, Is.False);
            Assert.That(result.AcceptsRanges, Is.True);
            Assert.That(await ReadAll(result.Content), Has.Length.EqualTo(100));
        }

        [Test]
        public async Task Open_WithARange_ShouldServeJustThoseBytes()
        {
            // Act
            var result = _localFileStreamer.Open(_path, "audio/mpeg", "bytes=90-");

            // Assert
            Assert.That(result!.IsPartial, Is.True);
            Assert.That(result.ContentLength, Is.EqualTo(10));
            Assert.That(result.ContentRange, Is.EqualTo("bytes 90-99/100"));
            Assert.That(await ReadAll(result.Content), Is.EqualTo(Enumerable.Range(90, 10).Select(x => (byte)x).ToArray()));
        }

        [Test]
        public async Task Open_WithARangePastTheEnd_ShouldServeTheWholeFile()
        {
            // Act
            var result = _localFileStreamer.Open(_path, "audio/mpeg", "bytes=500-");

            // Assert
            Assert.That(result!.IsPartial, Is.False);
            Assert.That(result.ContentLength, Is.EqualTo(100));
            await result.Content.DisposeAsync();
        }

        [Test]
        public void Open_WhenTheFileIsMissing_ShouldReturnNull()
        {
            // Act
            var result = _localFileStreamer.Open(_folder.FullPath("missing.mp3"), "audio/mpeg", null);

            // Assert
            Assert.That(result, Is.Null);
        }

        [TestCase("bytes=0-9", 0, 9)]
        [TestCase("bytes=10-", 10, 99)]
        [TestCase("bytes=50-500", 50, 99)]
        [TestCase("bytes=-20", 80, 99)]
        [TestCase("bytes=-500", 0, 99)]
        [TestCase("bytes=0-9, 20-29", 0, 9)]
        public void ParseRange_ShouldClampTheFirstRangeToTheFile(string header, long start, long end)
        {
            // Act
            var range = LocalFileStreamer.ParseRange(header, 100);

            // Assert
            Assert.That(range, Is.EqualTo((start, end)));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("rubbish")]
        [TestCase("items=0-9")]
        [TestCase("bytes=100-")]
        [TestCase("bytes=20-10")]
        public void ParseRange_WhenTheRangeCantBeServed_ShouldReturnNull(string? header)
        {
            // Act
            var range = LocalFileStreamer.ParseRange(header, 100);

            // Assert
            Assert.That(range, Is.Null);
        }
    }
}
