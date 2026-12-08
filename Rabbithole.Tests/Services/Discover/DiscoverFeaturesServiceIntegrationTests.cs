using Rabbithole.Domain.Services.Discover;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Discover
{
    [TestFixture]
    public class DiscoverFeaturesServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
        }

        [Test]
        public void GetFeatures_WhenEverythingIsSetUp_ShouldEnableEverything()
        {
            // Arrange
            var service = new DiscoverFeaturesService(
                MockFactory.CreateDeezerClient().Object,
                MockFactory.CreateLidarrClient().Object,
                MockFactory.CreateSlskdClient().Object,
                MockFactory.CreateYtDlpClient().Object);

            // Act
            var result = service.GetFeatures();

            // Assert
            Assert.That(result.GraphEnabled, Is.True);
            Assert.That(result.RequestsEnabled, Is.True);
            Assert.That(result.SoulseekStatusEnabled, Is.True);
            Assert.That(result.YouTubeEnabled, Is.True);
        }

        [Test]
        public void GetFeatures_WhenNothingIsSetUp_ShouldEnableNothing()
        {
            // Arrange
            var service = new DiscoverFeaturesService(
                MockFactory.CreateDeezerClient(isConfigured: false).Object,
                MockFactory.CreateLidarrClient(isConfigured: false).Object,
                MockFactory.CreateSlskdClient(isConfigured: false).Object,
                MockFactory.CreateYtDlpClient(isConfigured: false).Object);

            // Act
            var result = service.GetFeatures();

            // Assert
            Assert.That(result.GraphEnabled, Is.False);
            Assert.That(result.RequestsEnabled, Is.False);
            Assert.That(result.SoulseekStatusEnabled, Is.False);
            Assert.That(result.YouTubeEnabled, Is.False);
        }

        [Test]
        public void GetFeatures_WithOnlyLidarr_ShouldEnableOnlyRequests()
        {
            // Arrange
            var service = new DiscoverFeaturesService(
                MockFactory.CreateDeezerClient(isConfigured: false).Object,
                MockFactory.CreateLidarrClient().Object,
                MockFactory.CreateSlskdClient(isConfigured: false).Object,
                MockFactory.CreateYtDlpClient(isConfigured: false).Object);

            // Act
            var result = service.GetFeatures();

            // Assert
            Assert.That(result.GraphEnabled, Is.False);
            Assert.That(result.RequestsEnabled, Is.True);
            Assert.That(result.SoulseekStatusEnabled, Is.False);
        }
    }
}
