using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Requests;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Requests
{
    [TestFixture]
    public class RequestQuotaHelperTests : DatabaseIntegrationTestBase
    {
        private static readonly DateTime _now = new(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);

        private int _userId;
        private TestTimeProvider _timeProvider = null!;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _timeProvider = new TestTimeProvider(new DateTimeOffset(_now));
        }

        private RequestQuotaHelper CreateHelper(string? limit)
        {
            var settings = limit == null ? [] : new Dictionary<EnvironmentalSettingEnum, string> { { EnvironmentalSettingEnum.LidarrWeeklyRequestLimit, limit } };
            return new RequestQuotaHelper(DbContext, MockFactory.CreateEnvironmentalSettingHelper(settings).Object, _timeProvider);
        }

        private async Task SeedRequests(int userId, params int[] daysAgo)
        {
            foreach (var (days, index) in daysAgo.Select((x, i) => (x, i)))
            {
                await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, userId, $"album-{userId}-{index}", 100 + index, _now.AddDays(-days));
            }
        }

        [Test]
        public async Task GetAllowance_WithNoRequests_ShouldHaveTheFullAllowance()
        {
            // Arrange
            var helper = CreateHelper("3");

            // Act
            var result = await helper.GetAllowance(_userId);

            // Assert
            Assert.That(result.WeeklyLimit, Is.EqualTo(3));
            Assert.That(result.UsedThisWeek, Is.Zero);
            Assert.That(result.NextFreeAt, Is.Null);
            Assert.That(result.HasRequestsLeft, Is.True);
        }

        [Test]
        public async Task GetAllowance_ShouldOnlyCountTheLastSevenDays()
        {
            // Arrange
            await SeedRequests(_userId, 1, 6, 8, 30);
            var helper = CreateHelper("3");

            // Act
            var result = await helper.GetAllowance(_userId);

            // Assert
            Assert.That(result.UsedThisWeek, Is.EqualTo(2));
            Assert.That(result.HasRequestsLeft, Is.True);
        }

        [Test]
        public async Task GetAllowance_ShouldNotCountSomeoneElsesRequests()
        {
            // Arrange
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            await SeedRequests(other.Id, 1, 2, 3);
            var helper = CreateHelper("3");

            // Act
            var result = await helper.GetAllowance(_userId);

            // Assert
            Assert.That(result.UsedThisWeek, Is.Zero);
        }

        [Test]
        public async Task GetAllowance_WhenTheLimitIsUsed_ShouldSayWhenTheOldestDropsOut()
        {
            // Arrange
            await SeedRequests(_userId, 1, 2, 5);
            var helper = CreateHelper("3");

            // Act
            var result = await helper.GetAllowance(_userId);

            // Assert
            Assert.That(result.UsedThisWeek, Is.EqualTo(3));
            Assert.That(result.HasRequestsLeft, Is.False);
            Assert.That(result.NextFreeAt, Is.EqualTo(_now.AddDays(2)));
        }

        [Test]
        public async Task GetAllowance_WhenOverTheLimit_ShouldWaitUntilBelowItAgain()
        {
            // Arrange: the limit was lowered from 4 to 2 after four requests
            await SeedRequests(_userId, 1, 2, 3, 5);
            var helper = CreateHelper("2");

            // Act
            var result = await helper.GetAllowance(_userId);

            // Assert
            Assert.That(result.NextFreeAt, Is.EqualTo(_now.AddDays(5)));
        }

        [Test]
        public async Task GetAllowance_WhenTheLimitIsZero_ShouldHaveNoLimit()
        {
            // Arrange
            await SeedRequests(_userId, 1, 2, 3, 4, 5, 6);
            var helper = CreateHelper("0");

            // Act
            var result = await helper.GetAllowance(_userId);

            // Assert
            Assert.That(result.WeeklyLimit, Is.Null);
            Assert.That(result.UsedThisWeek, Is.EqualTo(6));
            Assert.That(result.HasRequestsLeft, Is.True);
            Assert.That(result.NextFreeAt, Is.Null);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("lots")]
        [TestCase("-1")]
        public async Task GetAllowance_WhenTheSettingIsMissingOrInvalid_ShouldHaveNoLimit(string? limit)
        {
            // Arrange
            await SeedRequests(_userId, 1, 2, 3, 4, 5, 6);
            var helper = CreateHelper(limit);

            // Act
            var result = await helper.GetAllowance(_userId);

            // Assert
            Assert.That(result.WeeklyLimit, Is.Null);
            Assert.That(result.HasRequestsLeft, Is.True);
            Assert.That(result.NextFreeAt, Is.Null);
        }
    }
}
