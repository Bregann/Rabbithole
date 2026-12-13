using ATL;
using Rabbithole.Domain.Helpers.Audiobooks;
using Rabbithole.Tests.Infrastructure;

namespace Rabbithole.Tests.Helpers.Audiobooks
{
    [TestFixture]
    public class AudioTagReaderTests
    {
        private TestAudioFolder _folder = null!;
        private AudioTagReader _audioTagReader = null!;

        [SetUp]
        public void SetUp()
        {
            _folder = new TestAudioFolder();
            _audioTagReader = new AudioTagReader();
        }

        [TearDown]
        public void TearDown()
        {
            _folder.Dispose();
        }

        [Test]
        public void Read_ShouldReadTheTagsChaptersAndFrontCover()
        {
            // Arrange
            var path = _folder.WriteAudio("book.wav", 12, track =>
            {
                track.Title = " Arrival ";
                track.Album = "The Lantern Keeper";
                track.Artist = "Ada Wren";
                track.AlbumArtist = "Ada Wren";
                track.Composer = "Tom Hale";
                track.Year = 2021;
                track.Description = "A lighthouse keeper's log.";
                track.Chapters = [new ChapterInfo(6_000, "Second"), new ChapterInfo(0, "First")];
                track.EmbeddedPictures.Add(PictureInfo.fromBinaryData([9, 9, 9], PictureInfo.PIC_TYPE.Back));
                track.EmbeddedPictures.Add(PictureInfo.fromBinaryData([1, 2, 3], PictureInfo.PIC_TYPE.Front));
            });

            // Act
            var tags = _audioTagReader.Read(path);

            // Assert
            Assert.That(tags, Is.Not.Null);
            Assert.That(tags!.Title, Is.EqualTo("Arrival"));
            Assert.That(tags.Album, Is.EqualTo("The Lantern Keeper"));
            Assert.That(tags.Artist, Is.EqualTo("Ada Wren"));
            Assert.That(tags.AlbumArtist, Is.EqualTo("Ada Wren"));
            Assert.That(tags.Composer, Is.EqualTo("Tom Hale"));
            Assert.That(tags.Year, Is.EqualTo(2021));
            Assert.That(tags.Description, Is.EqualTo("A lighthouse keeper's log."));
            Assert.That(tags.DurationSeconds, Is.EqualTo(12).Within(0.1));
            Assert.That(tags.Chapters.Select(x => (x.Title, x.StartSeconds)), Is.EqualTo(new[] { ("First", 0d), ("Second", 6d) }));
            Assert.That(tags.Picture, Is.EqualTo(new byte[] { 1, 2, 3 }));
        }

        [Test]
        public void Read_WhenThereIsNoDescription_ShouldUseTheComment()
        {
            // Arrange
            var path = _folder.WriteAudio("book.wav", 2, track => track.Comment = "From the comment");

            // Act
            var tags = _audioTagReader.Read(path);

            // Assert
            Assert.That(tags!.Description, Is.EqualTo("From the comment"));
        }

        [Test]
        public void Read_ForAnUntaggedFile_ShouldReturnItsLengthAndNoTags()
        {
            // Arrange
            var path = _folder.WriteAudio("Track 1.wav", 4);

            // Act
            var tags = _audioTagReader.Read(path);

            // Assert
            Assert.That(tags, Is.Not.Null);
            Assert.That(tags!.Title, Is.Null);
            Assert.That(tags.Album, Is.Null);
            Assert.That(tags.Year, Is.Null);
            Assert.That(tags.Chapters, Is.Empty);
            Assert.That(tags.Picture, Is.Null);
            Assert.That(tags.DurationSeconds, Is.EqualTo(4).Within(0.1));
        }

        [Test]
        public void Read_ForAFileThatIsNotAudio_ShouldReturnNull()
        {
            // Arrange
            var path = _folder.WriteFile("broken.mp3", [1, 2, 3, 4]);

            // Act
            var tags = _audioTagReader.Read(path);

            // Assert
            Assert.That(tags, Is.Null);
        }

        [Test]
        public void Read_ForAMissingFile_ShouldReturnNull()
        {
            // Act
            var tags = _audioTagReader.Read(_folder.FullPath("missing.mp3"));

            // Assert
            Assert.That(tags, Is.Null);
        }
    }
}
