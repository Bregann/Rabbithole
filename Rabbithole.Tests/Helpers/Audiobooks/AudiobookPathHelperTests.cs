using Rabbithole.Tests.Infrastructure;

namespace Rabbithole.Tests.Helpers.Audiobooks
{
    [TestFixture]
    public class AudiobookPathHelperTests
    {
        [Test]
        public void GetRootPath_ShouldReturnTheSettingAsAFullPath()
        {
            // Arrange
            var helper = MockFactory.CreateAudiobookPathHelper(" /audiobooks/ ");

            // Act
            var root = helper.GetRootPath();

            // Assert
            Assert.That(root, Is.EqualTo(Path.GetFullPath("/audiobooks/")));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void GetRootPath_WhenNotSetUp_ShouldReturnNull(string? setting)
        {
            // Arrange
            var helper = MockFactory.CreateAudiobookPathHelper(setting);

            // Act
            var root = helper.GetRootPath();

            // Assert
            Assert.That(root, Is.Null);
        }

        [Test]
        public void ResolvePath_ShouldPutTheStoredPathInsideTheFolder()
        {
            // Arrange
            var helper = MockFactory.CreateAudiobookPathHelper("/audiobooks");

            // Act
            var path = helper.ResolvePath("Ada Wren/The Lantern Keeper/01.mp3");

            // Assert
            Assert.That(path, Is.EqualTo(Path.GetFullPath(Path.Combine("/audiobooks", "Ada Wren", "The Lantern Keeper", "01.mp3"))));
        }

        [TestCase("../etc/passwd")]
        [TestCase("Author/../../secret.mp3")]
        [TestCase("/etc/passwd")]
        public void ResolvePath_WhenThePathLeavesTheFolder_ShouldReturnNull(string relativePath)
        {
            // Arrange
            var helper = MockFactory.CreateAudiobookPathHelper("/audiobooks");

            // Act
            var path = helper.ResolvePath(relativePath);

            // Assert
            Assert.That(path, Is.Null);
        }

        [Test]
        public void ResolvePath_WhenNotSetUp_ShouldReturnNull()
        {
            // Arrange
            var helper = MockFactory.CreateAudiobookPathHelper(null);

            // Act
            var path = helper.ResolvePath("Author/Book/01.mp3");

            // Assert
            Assert.That(path, Is.Null);
        }
    }
}
