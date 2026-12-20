using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Stations.Requests;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Stations;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Feedback;
using Rabbithole.Domain.Services.Radio;
using Rabbithole.Domain.Services.Stations;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Stations
{
    [TestFixture]
    public class StationsServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
        }

        private StationsService CreateService(string voiceId)
        {
            var currentUserHelper = MockFactory.CreateCurrentUserHelper().Object;
            var settings = new StationHostSettingsHelper(MockFactory.CreateEnvironmentalSettingHelper(new()
            {
                [EnvironmentalSettingEnum.ElevenLabsVoiceId] = voiceId,
                [EnvironmentalSettingEnum.StationHostName] = "Dougie"
            }).Object);

            var songs = new StationSongsService(_navidromeClient.Object, new RadioSongFilterService(DbContext, new BlocklistService(DbContext, currentUserHelper), currentUserHelper), currentUserHelper);
            var clips = new StationClipService(DbContext, new StationScheduleHelper(), settings, MockFactory.CreateBackgroundJobClient().Object,
                new StationVoicePauseHelper(), TimeProvider.System);
            return new StationsService(songs, clips, settings);
        }

        private void SetUpLibrary(int count)
        {
            _navidromeClient.Setup(x => x.GetRandomSongs(It.IsAny<NavidromeCredentials>(), It.IsAny<int>()))
                .ReturnsAsync([.. Enumerable.Range(1, count).Select(i => new NavidromeSong { Id = $"s-{i}", Title = $"Song {i}", Artist = $"Artist {i}" })]);
        }

        [Test]
        public async Task GetStation_ShouldReturnTheSongsWithTheHostBetweenThem()
        {
            // Arrange
            SetUpLibrary(25);

            // Act
            var result = await CreateService("voice-1").GetStation(new GetStationRequest { Kind = StationKind.Library, Opening = true, TimeZone = "Europe/London" });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Name, Is.EqualTo("Rabbithole Radio"));
            Assert.That(result.Value.HostName, Is.EqualTo("Dougie"));
            Assert.That(result.Value.Items.Count(x => x.Kind == MediaKind.Song), Is.EqualTo(25));
            // The opening ident, then a break every 3 to 5 songs: 4 to 7 more in 25 songs
            Assert.That(result.Value.Items.Count(x => x.Kind == MediaKind.HostClip), Is.InRange(5, 8));
            Assert.That(result.Value.Items[0].Kind, Is.EqualTo(MediaKind.Song));
        }

        [Test]
        public async Task GetStation_WhenTheHostIsOff_ShouldReturnJustTheSongs()
        {
            // Arrange
            SetUpLibrary(10);

            // Act
            var result = await CreateService("").GetStation(new GetStationRequest { Kind = StationKind.Library });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.HostName, Is.Null);
            Assert.That(result.Value.Items, Has.Length.EqualTo(10));
            Assert.That(result.Value.Items.Select(x => x.Kind), Is.All.EqualTo(MediaKind.Song));
        }

        [Test]
        public async Task GetStation_WhenThereAreNoSongs_ShouldReturnNotFound()
        {
            // Act
            var result = await CreateService("voice-1").GetStation(new GetStationRequest { Kind = StationKind.Genre, Id = "Polka" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("There are no songs in this genre"));
        }

        [Test]
        public async Task GetStation_ForABadRequest_ShouldFail()
        {
            // Act
            var result = await CreateService("voice-1").GetStation(new GetStationRequest { Kind = StationKind.Decade, Id = "soon" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Choose a decade"));
        }
    }
}
