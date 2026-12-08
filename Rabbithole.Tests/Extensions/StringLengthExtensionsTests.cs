using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class StringLengthExtensionsTests
    {
        [TestCase("Harbour Lights", 20, "Harbour Lights")]
        [TestCase("Harbour Lights", 14, "Harbour Lights")]
        [TestCase("Harbour Lights", 7, "Harbour")]
        public void Truncate_ShouldCutOnlyWhatDoesntFit(string value, int maxLength, string expected)
        {
            // Act
            var result = value.Truncate(maxLength);

            // Assert
            Assert.That(result, Is.EqualTo(expected));
        }
    }
}
