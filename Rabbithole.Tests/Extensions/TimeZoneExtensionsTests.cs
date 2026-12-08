using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class TimeZoneExtensionsTests
    {
        [TestCase(null)]
        [TestCase("")]
        [TestCase("Not/AZone")]
        public void ToTimeZone_WhenMissingOrUnknown_ShouldReturnUtc(string? timeZoneId)
        {
            // Act
            var zone = timeZoneId.ToTimeZone();

            // Assert
            Assert.That(zone, Is.EqualTo(TimeZoneInfo.Utc));
        }

        [Test]
        public void ToTimeZone_WhenKnown_ShouldReturnTheZone()
        {
            // Act
            var zone = " Europe/London ".ToTimeZone();

            // Assert
            Assert.That(zone.Id, Is.EqualTo("Europe/London"));
        }

        [TestCase("UTC", 2026, "2026-01-01T00:00:00")]
        [TestCase("America/New_York", 2026, "2026-01-01T05:00:00")]
        [TestCase("Asia/Tokyo", 2027, "2026-12-31T15:00:00")]
        public void StartOfYearUtc_ShouldReturnLocalMidnightAsUtc(string timeZoneId, int year, string expected)
        {
            // Act
            var start = timeZoneId.ToTimeZone().StartOfYearUtc(year);

            // Assert
            Assert.That(start, Is.EqualTo(DateTime.Parse(expected)));
            Assert.That(start.Kind, Is.EqualTo(DateTimeKind.Utc));
        }

        [Test]
        public void CurrentYear_WhenAheadOfUtcOnNewYearsEve_ShouldReturnTheNewYear()
        {
            // Arrange
            var utcNow = new DateTime(2026, 12, 31, 20, 0, 0, DateTimeKind.Utc);

            // Act
            var tokyo = "Asia/Tokyo".ToTimeZone().CurrentYear(utcNow);
            var london = "Europe/London".ToTimeZone().CurrentYear(utcNow);

            // Assert
            Assert.That(tokyo, Is.EqualTo(2027));
            Assert.That(london, Is.EqualTo(2026));
        }
    }
}
