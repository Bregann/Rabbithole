using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class PathExtensionsTests
    {
        private static readonly string _root = Path.Combine(Path.GetTempPath(), "books");

        [Test]
        public void ToRelativePath_ShouldUseForwardSlashes()
        {
            // Arrange
            var fullPath = Path.Combine(_root, "Author", "Book", "CD1", "01.mp3");

            // Act & Assert
            Assert.That(fullPath.ToRelativePath(_root), Is.EqualTo("Author/Book/CD1/01.mp3"));
        }

        [Test]
        public void ToRelativePath_ForAFileInTheRoot_ShouldBeItsName()
        {
            // Act & Assert
            Assert.That(Path.Combine(_root, "01.mp3").ToRelativePath(_root), Is.EqualTo("01.mp3"));
        }

        [Test]
        public void ToRelativePath_ForTheRootItself_ShouldBeADot()
        {
            // Act & Assert
            Assert.That(_root.ToRelativePath(_root), Is.EqualTo("."));
        }
    }
}
