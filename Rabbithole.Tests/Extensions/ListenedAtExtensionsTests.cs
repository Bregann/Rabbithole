using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class ListenedAtExtensionsTests
    {
        private static readonly DateTime _now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        [Test]
        public void ToListenedAt_WhenNotGiven_ShouldBeNow()
        {
            // Act
            var result = ((DateTime?)null).ToListenedAt(_now);

            // Assert
            Assert.That(result, Is.EqualTo(_now));
        }

        [Test]
        public void ToListenedAt_WhenEarlier_ShouldBeThatTime()
        {
            // Arrange
            DateTime? listenedAt = _now.AddHours(-3);

            // Act
            var result = listenedAt.ToListenedAt(_now);

            // Assert
            Assert.That(result, Is.EqualTo(_now.AddHours(-3)));
            Assert.That(result.Kind, Is.EqualTo(DateTimeKind.Utc));
        }

        [Test]
        public void ToListenedAt_WhenInTheFuture_ShouldBeNow()
        {
            // Arrange
            DateTime? listenedAt = _now.AddHours(1);

            // Act
            var result = listenedAt.ToListenedAt(_now);

            // Assert
            Assert.That(result, Is.EqualTo(_now));
        }

        [Test]
        public void ToListenedAt_WhenUnspecifiedKind_ShouldTreatItAsUtc()
        {
            // Arrange
            DateTime? listenedAt = new DateTime(2026, 6, 1, 9, 0, 0, DateTimeKind.Unspecified);

            // Act
            var result = listenedAt.ToListenedAt(_now);

            // Assert
            Assert.That(result, Is.EqualTo(new DateTime(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc)));
            Assert.That(result.Kind, Is.EqualTo(DateTimeKind.Utc));
        }
    }
}
