using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class StringBlankExtensionsTests
    {
        [TestCase("Harry Hill", "Harry Hill")]
        [TestCase("  Harry Hill \n", "Harry Hill")]
        [TestCase("", null)]
        [TestCase("   \t", null)]
        [TestCase(null, null)]
        public void TrimToNull_ShouldTrimOrReturnNullWhenBlank(string? value, string? expected)
        {
            // Act & Assert
            Assert.That(value.TrimToNull(), Is.EqualTo(expected));
        }
    }
}
