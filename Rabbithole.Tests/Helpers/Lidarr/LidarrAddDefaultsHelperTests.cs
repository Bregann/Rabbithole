using Moq;
using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Lidarr;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Lidarr
{
    [TestFixture]
    public class LidarrAddDefaultsHelperTests
    {
        private Mock<ILidarrClient> _lidarrClient = null!;

        [SetUp]
        public void SetUp()
        {
            _lidarrClient = MockFactory.CreateLidarrClient();
        }

        private LidarrAddDefaultsHelper CreateHelper(Dictionary<EnvironmentalSettingEnum, string>? settings = null)
        {
            return new LidarrAddDefaultsHelper(_lidarrClient.Object, MockFactory.CreateEnvironmentalSettingHelper(settings).Object);
        }

        [Test]
        public async Task GetDefaults_WhenEverySettingIsSet_ShouldUseThemWithoutAskingLidarr()
        {
            // Arrange
            var helper = CreateHelper(new()
            {
                { EnvironmentalSettingEnum.LidarrRootFolderPath, "/music/requests" },
                { EnvironmentalSettingEnum.LidarrQualityProfileId, "4" },
                { EnvironmentalSettingEnum.LidarrMetadataProfileId, "2" }
            });

            // Act
            var result = await helper.GetDefaults();

            // Assert
            Assert.That(result.RootFolderPath, Is.EqualTo("/music/requests"));
            Assert.That(result.QualityProfileId, Is.EqualTo(4));
            Assert.That(result.MetadataProfileId, Is.EqualTo(2));
            _lidarrClient.Verify(x => x.GetRootFolders(), Times.Never);
        }

        [Test]
        public async Task GetDefaults_WithNoSettings_ShouldUseTheFirstRootFolderAndItsDefaults()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetRootFolders()).ReturnsAsync(
            [
                new LidarrRootFolder { Path = "/music", DefaultQualityProfileId = 3, DefaultMetadataProfileId = 5 },
                new LidarrRootFolder { Path = "/other", DefaultQualityProfileId = 9, DefaultMetadataProfileId = 9 }
            ]);
            var helper = CreateHelper();

            // Act
            var result = await helper.GetDefaults();

            // Assert
            Assert.That(result.RootFolderPath, Is.EqualTo("/music"));
            Assert.That(result.QualityProfileId, Is.EqualTo(3));
            Assert.That(result.MetadataProfileId, Is.EqualTo(5));
        }

        [Test]
        public async Task GetDefaults_WhenTheRootFolderHasNoDefaults_ShouldUseTheFirstProfiles()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetRootFolders()).ReturnsAsync([new LidarrRootFolder { Path = "/music" }]);
            _lidarrClient.Setup(x => x.GetQualityProfiles()).ReturnsAsync([new LidarrProfile { Id = 7, Name = "Lossless" }]);
            _lidarrClient.Setup(x => x.GetMetadataProfiles()).ReturnsAsync([new LidarrProfile { Id = 8, Name = "Standard" }]);
            var helper = CreateHelper();

            // Act
            var result = await helper.GetDefaults();

            // Assert
            Assert.That(result.QualityProfileId, Is.EqualTo(7));
            Assert.That(result.MetadataProfileId, Is.EqualTo(8));
        }

        [Test]
        public async Task GetDefaults_WithOnlyTheRootFolderSet_ShouldTakeThatFoldersDefaults()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetRootFolders()).ReturnsAsync(
            [
                new LidarrRootFolder { Path = "/music", DefaultQualityProfileId = 3, DefaultMetadataProfileId = 5 },
                new LidarrRootFolder { Path = "/music/requests", DefaultQualityProfileId = 6, DefaultMetadataProfileId = 1 }
            ]);
            var helper = CreateHelper(new() { { EnvironmentalSettingEnum.LidarrRootFolderPath, "/music/requests" } });

            // Act
            var result = await helper.GetDefaults();

            // Assert
            Assert.That(result.RootFolderPath, Is.EqualTo("/music/requests"));
            Assert.That(result.QualityProfileId, Is.EqualTo(6));
            Assert.That(result.MetadataProfileId, Is.EqualTo(1));
        }

        [Test]
        public async Task GetDefaults_WhenLidarrHasNoRootFolder_ShouldThrow()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetRootFolders()).ReturnsAsync([]);
            var helper = CreateHelper();

            // Act / Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(helper.GetDefaults);
            Assert.That(ex!.Message, Is.EqualTo("Lidarr has no root folder to put requested music in"));
        }

        [Test]
        public async Task GetDefaults_WhenLidarrHasNoQualityProfile_ShouldThrow()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetRootFolders()).ReturnsAsync([new LidarrRootFolder { Path = "/music" }]);
            _lidarrClient.Setup(x => x.GetQualityProfiles()).ReturnsAsync([]);
            var helper = CreateHelper();

            // Act / Assert
            await Assert.ThrowsAsync<InvalidOperationException>(helper.GetDefaults);
        }
    }
}
