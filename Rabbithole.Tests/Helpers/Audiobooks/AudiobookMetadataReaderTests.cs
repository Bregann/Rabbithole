using Moq;
using Rabbithole.Domain.DTOs.Audiobooks;
using Rabbithole.Domain.DTOs.AudioTags;
using Rabbithole.Domain.Helpers.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Audiobooks;
using Rabbithole.Tests.Infrastructure;

namespace Rabbithole.Tests.Helpers.Audiobooks
{
    [TestFixture]
    public class AudiobookMetadataReaderTests
    {
        private Mock<IAudioTagReader> _audioTagReader = null!;
        private AudiobookMetadataReader _audiobookMetadataReader = null!;

        [SetUp]
        public void SetUp()
        {
            _audioTagReader = new Mock<IAudioTagReader>();
            _audiobookMetadataReader = new AudiobookMetadataReader(_audioTagReader.Object);
        }

        private static AudiobookFolder Folder(string relativePath, string? coverImagePath, params string[] files) => new()
        {
            RelativePath = relativePath,
            CoverImagePath = coverImagePath,
            Files = files.Select(x => new AudiobookFolderFile { RelativePath = x, FullPath = $"/books/{x}", SizeBytes = 100, ModifiedAt = DateTime.UtcNow }).ToArray()
        };

        private void SetTags(string relativePath, AudioFileTags? tags) => _audioTagReader.Setup(x => x.Read($"/books/{relativePath}")).Returns(tags);

        [Test]
        public void Read_ShouldTakeTheBookFromTheFirstFilesTags()
        {
            // Arrange
            var folder = Folder("Folder Author/Folder Title", null, "Folder Author/Folder Title/01.mp3", "Folder Author/Folder Title/02.mp3");
            SetTags(folder.Files[0].RelativePath, new AudioFileTags
            {
                Title = "Arrival",
                Album = "The Lantern Keeper",
                Artist = "Track Artist",
                AlbumArtist = "Ada Wren",
                Composer = "Tom Hale",
                Year = 2021,
                DurationSeconds = 100.4,
                Picture = [1]
            });
            SetTags(folder.Files[1].RelativePath, new AudioFileTags { Description = "Found on the second file", DurationSeconds = 50.6, Picture = [2] });

            // Act
            var metadata = _audiobookMetadataReader.Read(folder);

            // Assert
            Assert.That(metadata, Is.Not.Null);
            Assert.That(metadata!.Title, Is.EqualTo("The Lantern Keeper"));
            Assert.That(metadata.Author, Is.EqualTo("Ada Wren"));
            Assert.That(metadata.Narrator, Is.EqualTo("Tom Hale"));
            Assert.That(metadata.Year, Is.EqualTo(2021));
            Assert.That(metadata.Description, Is.EqualTo("Found on the second file"));
            Assert.That(metadata.Cover, Is.EqualTo(new byte[] { 1 }));
            Assert.That(metadata.Files.Select(x => (x.Title, x.DurationSeconds, x.ContentType)), Is.EqualTo(new[] { ("Arrival", 100, "audio/mpeg"), ("02", 51, "audio/mpeg") }));
            Assert.That(metadata.Chapters.Select(x => (x.Title, x.FileIndex, x.StartSeconds)), Is.EqualTo(new[] { ("Arrival", 0, 0d), ("02", 1, 0d) }));
        }

        [Test]
        public void Read_WithoutTags_ShouldUseTheFolderNames()
        {
            // Arrange
            var folder = Folder("The Tall Pines/Notes from the Hill", null, "The Tall Pines/Notes from the Hill/Track 1.mp3");
            SetTags(folder.Files[0].RelativePath, new AudioFileTags { DurationSeconds = 80 });

            // Act
            var metadata = _audiobookMetadataReader.Read(folder);

            // Assert
            Assert.That(metadata!.Title, Is.EqualTo("Notes from the Hill"));
            Assert.That(metadata.Author, Is.EqualTo("The Tall Pines"));
            Assert.That(metadata.Narrator, Is.Null);
            Assert.That(metadata.Files.Single().Title, Is.EqualTo("Notes from the Hill"));
        }

        [Test]
        public void Read_ForUntaggedFilesInDiscFolders_ShouldNameEachAfterItsDisc()
        {
            // Arrange
            var folder = Folder("Author/Book", null, "Author/Book/intro.mp3", "Author/Book/CD 1/Track 1.mp3", "Author/Book/CD 2/Track 1.mp3");
            foreach (var file in folder.Files)
            {
                SetTags(file.RelativePath, new AudioFileTags { DurationSeconds = 60 });
            }

            // Act
            var metadata = _audiobookMetadataReader.Read(folder);

            // Assert
            Assert.That(metadata!.Files.Select(x => x.Title), Is.EqualTo(new[] { "intro", "CD 1 · Track 1", "CD 2 · Track 1" }));
        }

        [Test]
        public void Read_ForASingleFileBookAtTheTop_ShouldUseItsTitleAndNoAuthor()
        {
            // Arrange
            var folder = Folder("Dune.m4b", null, "Dune.m4b");
            SetTags("Dune.m4b", new AudioFileTags { Title = "Dune", DurationSeconds = 1000 });

            // Act
            var metadata = _audiobookMetadataReader.Read(folder);

            // Assert
            Assert.That(metadata!.Title, Is.EqualTo("Dune"));
            Assert.That(metadata.Author, Is.Null);
        }

        [Test]
        public void Read_WhenTheComposerIsTheAuthor_ShouldNotNameANarrator()
        {
            // Arrange
            var folder = Folder("Juno Grey/Small Hours", null, "Juno Grey/Small Hours/book.m4b");
            SetTags(folder.Files[0].RelativePath, new AudioFileTags { Artist = "Juno Grey", Composer = "juno grey", DurationSeconds = 100 });

            // Act
            var metadata = _audiobookMetadataReader.Read(folder);

            // Assert
            Assert.That(metadata!.Narrator, Is.Null);
        }

        [Test]
        public void Read_ShouldTurnChapterMarksIntoChapters()
        {
            // Arrange
            var folder = Folder("Author/Book", null, "Author/Book/book.m4b");
            SetTags(folder.Files[0].RelativePath, new AudioFileTags
            {
                Title = "Book",
                DurationSeconds = 300,
                Chapters =
                [
                    new AudioFileChapter { Title = "Opening", StartSeconds = 0 },
                    new AudioFileChapter { Title = null, StartSeconds = 100 },
                    new AudioFileChapter { Title = "Past the end", StartSeconds = 400 }
                ]
            });

            // Act
            var metadata = _audiobookMetadataReader.Read(folder);

            // Assert
            Assert.That(metadata!.Chapters.Select(x => (x.Title, x.StartSeconds, x.DurationSeconds)), Is.EqualTo(new[] { ("Opening", 0d, 100d), ("Chapter 2", 100d, 200d) }));
        }

        [Test]
        public void Read_ShouldSkipUnreadableFiles()
        {
            // Arrange
            var folder = Folder("Author/Book", null, "Author/Book/01.mp3", "Author/Book/02.mp3");
            SetTags(folder.Files[0].RelativePath, null);
            SetTags(folder.Files[1].RelativePath, new AudioFileTags { DurationSeconds = 60 });

            // Act
            var metadata = _audiobookMetadataReader.Read(folder);

            // Assert
            Assert.That(metadata!.Files.Select(x => x.RelativePath), Is.EqualTo(new[] { "Author/Book/02.mp3" }));
            Assert.That(metadata.Chapters.Single().FileIndex, Is.EqualTo(0));
        }

        [Test]
        public void Read_WhenNothingIsPlayable_ShouldReturnNull()
        {
            // Arrange
            var folder = Folder("Author/Book", null, "Author/Book/01.mp3");
            SetTags(folder.Files[0].RelativePath, null);

            // Act
            var metadata = _audiobookMetadataReader.Read(folder);

            // Assert
            Assert.That(metadata, Is.Null);
        }

        [Test]
        public void Read_WithNoEmbeddedPicture_ShouldUseTheFoldersImage()
        {
            // Arrange
            using var images = new TestAudioFolder();
            var coverPath = images.WriteFile("cover.jpg", [7, 7]);
            var folder = Folder("Author/Book", coverPath, "Author/Book/01.mp3");
            SetTags(folder.Files[0].RelativePath, new AudioFileTags { DurationSeconds = 60 });

            // Act
            var metadata = _audiobookMetadataReader.Read(folder);

            // Assert
            Assert.That(metadata!.Cover, Is.EqualTo(new byte[] { 7, 7 }));
        }

        [Test]
        public void Read_WhenTheFoldersImageHasGone_ShouldHaveNoCover()
        {
            // Arrange
            var folder = Folder("Author/Book", "/books/missing-cover.jpg", "Author/Book/01.mp3");
            SetTags(folder.Files[0].RelativePath, new AudioFileTags { DurationSeconds = 60 });

            // Act
            var metadata = _audiobookMetadataReader.Read(folder);

            // Assert
            Assert.That(metadata!.Cover, Is.Null);
        }
    }
}
