using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class NaturalSortExtensionsTests
    {
        [Test]
        public void OrderByNatural_ShouldSortNumbersByValue()
        {
            // Arrange
            string[] names = ["Chapter 10.mp3", "chapter 2.mp3", "Chapter 1.mp3", "Chapter 02b.mp3", "Intro.mp3"];

            // Act
            var sorted = names.OrderByNatural(x => x).ToArray();

            // Assert
            Assert.That(sorted, Is.EqualTo(new[] { "Chapter 1.mp3", "chapter 2.mp3", "Chapter 02b.mp3", "Chapter 10.mp3", "Intro.mp3" }));
        }

        [TestCase("CD 2", "CD 0000000002")]
        [TestCase("007", "0000000007")]
        [TestCase("Part 0", "Part 0000000000")]
        [TestCase("no digits", "no digits")]
        public void ToSortKey_ShouldPadEveryNumber(string value, string expected)
        {
            // Act
            var key = NaturalSortExtensions.ToSortKey(value);

            // Assert
            Assert.That(key, Is.EqualTo(expected));
        }
    }
}
