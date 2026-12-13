using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Discord;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Discord;
using Rabbithole.Tests.Infrastructure;
using System.Web;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Discord
{
    [TestFixture]
    public class DiscordPresenceServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private int _userId;
        private PresenceCoverStore _presenceCoverStore = null!;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _presenceCoverStore = new PresenceCoverStore(TimeProvider.System);
        }

        private DiscordPresenceService CreateService(Dictionary<EnvironmentalSettingEnum, string>? settings = null) => new(
            MockFactory.CreateEnvironmentalSettingHelper(settings).Object,
            _presenceCoverStore,
            MockFactory.CreateCurrentUserHelper(_userId).Object,
            MockFactory.CreateRequestUrlHelper("https://rabbitholeapi.example.com").Object);

        [Test]
        public void GetDiscordSettings_ShouldReturnTheClientId()
        {
            // Arrange
            var service = CreateService(new() { [EnvironmentalSettingEnum.DiscordClientId] = " 1234567890123456789 " });

            // Act
            var settings = service.GetDiscordSettings();

            // Assert
            Assert.That(settings.ClientId, Is.EqualTo("1234567890123456789"));
        }

        [Test]
        public void GetDiscordSettings_WhenSettingEmpty_ShouldReturnNoClientId()
        {
            // Arrange
            var service = CreateService(new() { [EnvironmentalSettingEnum.DiscordClientId] = "" });

            // Act
            var settings = service.GetDiscordSettings();

            // Assert
            Assert.That(settings.ClientId, Is.Null);
        }

        [Test]
        public void GetDiscordSettings_WhenSettingMissing_ShouldReturnNoClientId()
        {
            // Act
            var settings = CreateService().GetDiscordSettings();

            // Assert
            Assert.That(settings.ClientId, Is.Null);
        }

        [Test]
        public void GetPresenceCover_ShouldReturnAShortLinkToTheUsersCover()
        {
            // Act
            var result = CreateService().GetPresenceCover("al-1");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.CoverArtUrl, Does.StartWith("https://rabbitholeapi.example.com/api/Discord/PresenceCoverArt?code="));
            Assert.That(result.Value.CoverArtUrl, Has.Length.LessThanOrEqualTo(128));

            var code = HttpUtility.ParseQueryString(new Uri(result.Value.CoverArtUrl).Query)["code"]!;
            var cover = _presenceCoverStore.Get(code);
            Assert.That(cover, Is.Not.Null);
            Assert.That(cover!.UserId, Is.EqualTo(_userId));
            Assert.That(cover.CoverArtId, Is.EqualTo("al-1"));
        }

        [TestCase("")]
        [TestCase("  ")]
        public void GetPresenceCover_WhenNoCoverArtId_ShouldFail(string coverArtId)
        {
            // Act
            var result = CreateService().GetPresenceCover(coverArtId);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Choose a cover to show"));
        }
    }
}
