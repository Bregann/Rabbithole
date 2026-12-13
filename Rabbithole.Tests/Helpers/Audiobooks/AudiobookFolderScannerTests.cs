using Rabbithole.Domain.Helpers.Audiobooks;
using Rabbithole.Tests.Infrastructure;

namespace Rabbithole.Tests.Helpers.Audiobooks
{
    /// <summary>The scanner only looks at names and sizes, so most files here are a few bytes rather than real audio</summary>
    [TestFixture]
    public class AudiobookFolderScannerTests
    {
        private TestAudioFolder _folder = null!;
        private AudiobookFolderScanner _audiobookFolderScanner = null!;

        [SetUp]
        public void SetUp()
        {
            _folder = new TestAudioFolder();
            _audiobookFolderScanner = new AudiobookFolderScanner();
        }

        [TearDown]
        public void TearDown()
        {
            _folder.Dispose();
        }

        private void Touch(params string[] relativePaths)
        {
            foreach (var path in relativePaths)
            {
                _folder.WriteFile(path, [1, 2, 3]);
            }
        }

        [Test]
        public void FindBooks_ShouldMakeEachFolderOfAudioOneBookWithItsFilesInNaturalOrder()
        {
            // Arrange
            Touch("Ada Wren/The Lantern Keeper/Chapter 10.mp3", "Ada Wren/The Lantern Keeper/Chapter 2.mp3", "Ada Wren/The Lantern Keeper/notes.txt",
                "Bea Lowe/Cold Water/01.m4a");

            // Act
            var books = _audiobookFolderScanner.FindBooks(_folder.Root);

            // Assert
            Assert.That(books.Select(x => x.RelativePath), Is.EqualTo(new[] { "Ada Wren/The Lantern Keeper", "Bea Lowe/Cold Water" }));
            Assert.That(books[0].Files.Select(x => x.RelativePath), Is.EqualTo(new[]
            {
                "Ada Wren/The Lantern Keeper/Chapter 2.mp3",
                "Ada Wren/The Lantern Keeper/Chapter 10.mp3"
            }));
            Assert.That(books[0].Files[0].FullPath, Is.EqualTo(_folder.FullPath("Ada Wren/The Lantern Keeper/Chapter 2.mp3")));
            Assert.That(books[0].Files[0].SizeBytes, Is.EqualTo(3));
        }

        [Test]
        public void FindBooks_ShouldJoinDiscFoldersIntoTheBookAboveThem()
        {
            // Arrange
            Touch("Author/Book/Disc 2/01.mp3", "Author/Book/CD 1/02.mp3", "Author/Book/CD 1/01.mp3", "Author/Book/Part 3/01.mp3", "Author/Book/intro.mp3");

            // Act
            var books = _audiobookFolderScanner.FindBooks(_folder.Root);

            // Assert
            Assert.That(books, Has.Length.EqualTo(1));
            Assert.That(books[0].RelativePath, Is.EqualTo("Author/Book"));
            Assert.That(books[0].Files.Select(x => x.RelativePath), Is.EqualTo(new[]
            {
                "Author/Book/intro.mp3",
                "Author/Book/CD 1/01.mp3",
                "Author/Book/CD 1/02.mp3",
                "Author/Book/Disc 2/01.mp3",
                "Author/Book/Part 3/01.mp3"
            }));
        }

        [Test]
        public void FindBooks_ForDiscFoldersWithNothingAbove_ShouldStillMakeOneBook()
        {
            // Arrange
            Touch("Author/Book/CD 1/01.mp3", "Author/Book/CD 2/01.mp3");

            // Act
            var books = _audiobookFolderScanner.FindBooks(_folder.Root);

            // Assert
            Assert.That(books.Select(x => x.RelativePath), Is.EqualTo(new[] { "Author/Book" }));
            Assert.That(books[0].Files, Has.Length.EqualTo(2));
        }

        [Test]
        public void FindBooks_ForDifferentlyNamedM4bFiles_ShouldMakeEachOneABook()
        {
            // Arrange
            Touch("Frank Herbert/Dune.m4b", "Frank Herbert/Dune Messiah.m4b");

            // Act
            var books = _audiobookFolderScanner.FindBooks(_folder.Root);

            // Assert
            Assert.That(books.Select(x => x.RelativePath), Is.EqualTo(new[] { "Frank Herbert/Dune Messiah.m4b", "Frank Herbert/Dune.m4b" }));
            Assert.That(books.All(x => x.Files.Length == 1 && x.CoverImagePath == null), Is.True);
        }

        [Test]
        public void FindBooks_ForNumberedM4bParts_ShouldMakeOneBook()
        {
            // Arrange
            Touch("Author/Book/Book - Part 1.m4b", "Author/Book/Book - Part 2.m4b");

            // Act
            var books = _audiobookFolderScanner.FindBooks(_folder.Root);

            // Assert
            Assert.That(books.Select(x => x.RelativePath), Is.EqualTo(new[] { "Author/Book" }));
            Assert.That(books[0].Files, Has.Length.EqualTo(2));
        }

        [Test]
        public void FindBooks_ShouldPreferACoverNamedImage()
        {
            // Arrange
            Touch("Author/Book/01.mp3", "Author/Book/back.jpg", "Author/Book/Folder.png");

            // Act
            var books = _audiobookFolderScanner.FindBooks(_folder.Root);

            // Assert
            Assert.That(books[0].CoverImagePath, Is.EqualTo(_folder.FullPath("Author/Book/Folder.png")));
        }

        [Test]
        public void FindBooks_WithNoCoverNamedImage_ShouldUseAnyImage()
        {
            // Arrange
            Touch("Author/Book/01.mp3", "Author/Book/scan.jpg");

            // Act
            var books = _audiobookFolderScanner.FindBooks(_folder.Root);

            // Assert
            Assert.That(books[0].CoverImagePath, Is.EqualTo(_folder.FullPath("Author/Book/scan.jpg")));
        }

        [Test]
        public void FindBooks_ShouldSkipHiddenFoldersAndFiles()
        {
            // Arrange
            Touch("Author/Book/01.mp3", "Author/Book/.01.mp3", "Author/@eaDir/01.mp3", ".stfolder/01.mp3");

            // Act
            var books = _audiobookFolderScanner.FindBooks(_folder.Root);

            // Assert
            Assert.That(books.Select(x => x.RelativePath), Is.EqualTo(new[] { "Author/Book" }));
            Assert.That(books[0].Files, Has.Length.EqualTo(1));
        }

        [Test]
        public void FindBooks_ForAnEmptyFolder_ShouldFindNothing()
        {
            // Act
            var books = _audiobookFolderScanner.FindBooks(_folder.Root);

            // Assert
            Assert.That(books, Is.Empty);
        }
    }
}
