using Rabbithole.Domain.Helpers.Stations;

namespace Rabbithole.Tests.Helpers.Stations
{
    [TestFixture]
    public class StationVoicePauseHelperTests
    {
        private static readonly DateTime _now = new(2026, 12, 19, 9, 0, 0, DateTimeKind.Utc);

        [Test]
        public void IsPaused_WhenNeverPaused_ShouldReturnFalse()
        {
            // Act & Assert
            Assert.That(new StationVoicePauseHelper().IsPaused(_now), Is.False);
        }

        [Test]
        public void IsPaused_ShouldLastUntilTheGivenTime()
        {
            // Arrange
            var helper = new StationVoicePauseHelper();

            // Act
            helper.PauseUntil(_now.AddHours(2), "test");

            // Assert
            Assert.That(helper.IsPaused(_now), Is.True);
            Assert.That(helper.IsPaused(_now.AddHours(2)), Is.False);
        }
    }
}
