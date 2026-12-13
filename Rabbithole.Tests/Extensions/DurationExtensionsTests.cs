using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class DurationExtensionsTests
    {
        [TestCase(0, 0)]
        [TestCase(29, 0)]
        [TestCase(30, 1)]
        [TestCase(89, 1)]
        [TestCase(90, 2)]
        [TestCase(3600, 60)]
        public void ToRoundedMinutes_ShouldRoundToTheNearestMinuteWithHalvesUp(int seconds, int expected)
        {
            // Act
            var result = seconds.ToRoundedMinutes();

            // Assert
            Assert.That(result, Is.EqualTo(expected));
        }
    }
}
