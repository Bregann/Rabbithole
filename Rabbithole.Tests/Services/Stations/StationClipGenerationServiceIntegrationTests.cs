using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Stations;
using Rabbithole.Domain.Interfaces.Api.Stations;
using Rabbithole.Domain.Interfaces.Helpers.Stations;
using Rabbithole.Domain.Services.Stations;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Stations
{
    [TestFixture]
    public class StationClipGenerationServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private static readonly DateTime _now = new(2026, 12, 19, 9, 0, 0, DateTimeKind.Utc);

        private Mock<IHostLineWriter> _writer = null!;
        private Mock<IStationVoiceService> _voice = null!;
        private StationClipGenerationService _service = null!;

        protected override Task CustomSetUp()
        {
            _writer = new Mock<IHostLineWriter>();
            _writer.Setup(x => x.WriteLine(It.IsAny<HostLinePrompt>())).ReturnsAsync("  It's raining in the hallway!  ");
            _voice = new Mock<IStationVoiceService>();
            _voice.Setup(x => x.CanSpeak()).ReturnsAsync(true);
            _voice.Setup(x => x.Speak(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(new HostSpeech { Data = [9, 8, 7], ContentType = "audio/mpeg", DurationSeconds = 4 });

            var settings = new StationHostSettingsHelper(MockFactory.CreateEnvironmentalSettingHelper(new()
            {
                [EnvironmentalSettingEnum.ElevenLabsVoiceId] = "voice-1"
            }).Object);

            _service = new StationClipGenerationService(DbContext, _writer.Object, new HostPromptBuilder(settings), _voice.Object,
                MockFactory.CreateTimeProvider(_now).Object);
            return Task.CompletedTask;
        }

        [Test]
        public async Task GenerateClip_ShouldWriteSpeakAndKeepTheClip()
        {
            // Arrange
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Pending, text: null);

            // Act
            var ready = await _service.GenerateClip(clip.Id);

            // Assert
            Assert.That(ready, Is.True);
            var saved = await DbContext.StationClips.AsNoTracking().SingleAsync();
            Assert.That(saved.Status, Is.EqualTo(StationClipStatus.Ready));
            Assert.That(saved.Text, Is.EqualTo("It's raining in the hallway!"));
            Assert.That(saved.DurationSeconds, Is.EqualTo(4));
            Assert.That(saved.StatusChangedAt, Is.EqualTo(_now));

            var audio = await DbContext.StationClipAudio.AsNoTracking().SingleAsync();
            Assert.That(audio.StationClipId, Is.EqualTo(clip.Id));
            Assert.That(audio.Data, Is.EqualTo(new byte[] { 9, 8, 7 }));
            _voice.Verify(x => x.Speak("It's raining in the hallway!", "voice-1"), Times.Once);
        }

        [Test]
        public async Task GenerateClip_ShouldShowTheWriterTheLinesAlreadyInThePool()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedStationClip(DbContext, text: "Foggy on the landing");
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Pending, text: null);

            // Act
            await _service.GenerateClip(clip.Id);

            // Assert
            _writer.Verify(x => x.WriteLine(It.Is<HostLinePrompt>(p => p.UserPrompt.Contains("- Foggy on the landing"))), Times.Once);
        }

        [Test]
        public async Task GenerateClip_WhenTheLineIsAlreadyWritten_ShouldOnlySpeakIt()
        {
            // Arrange
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Pending, text: "Already written");

            // Act
            var ready = await _service.GenerateClip(clip.Id);

            // Assert
            Assert.That(ready, Is.True);
            _writer.Verify(x => x.WriteLine(It.IsAny<HostLinePrompt>()), Times.Never);
            _voice.Verify(x => x.Speak("Already written", "voice-1"), Times.Once);
        }

        [Test]
        public async Task GenerateClip_WhenAlreadyReady_ShouldSayItsReadyWithoutMakingItAgain()
        {
            // Arrange
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext);

            // Act
            var ready = await _service.GenerateClip(clip.Id);

            // Assert
            Assert.That(ready, Is.True);
            _voice.Verify(x => x.Speak(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task GenerateClip_WhenSomeoneElseIsMakingIt_ShouldLeaveItAlone()
        {
            // Arrange
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Generating, text: null, statusChangedAt: _now.AddSeconds(-30));

            // Act
            var ready = await _service.GenerateClip(clip.Id);

            // Assert
            Assert.That(ready, Is.False);
            _writer.Verify(x => x.WriteLine(It.IsAny<HostLinePrompt>()), Times.Never);
            Assert.That((await DbContext.StationClips.AsNoTracking().SingleAsync()).Status, Is.EqualTo(StationClipStatus.Generating));
        }

        [Test]
        public async Task GenerateClip_WhenAbandonedMidWay_ShouldMakeIt()
        {
            // Arrange
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Generating, text: null, statusChangedAt: _now.AddMinutes(-15));

            // Act
            var ready = await _service.GenerateClip(clip.Id);

            // Assert
            Assert.That(ready, Is.True);
        }

        [Test]
        public async Task GenerateClip_WhenTheWriterDeclines_ShouldDeleteTheClip()
        {
            // Arrange
            _writer.Setup(x => x.WriteLine(It.IsAny<HostLinePrompt>())).ReturnsAsync((string?)null);
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Pending, text: null);

            // Act
            var ready = await _service.GenerateClip(clip.Id);

            // Assert
            Assert.That(ready, Is.False);
            Assert.That(await DbContext.StationClips.AnyAsync(), Is.False);
        }

        [Test]
        public async Task GenerateClip_WhenTheVoiceIsMissing_ShouldDeleteTheClip()
        {
            // Arrange
            _voice.Setup(x => x.Speak(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync((HostSpeech?)null);
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Pending, text: null);

            // Act
            var ready = await _service.GenerateClip(clip.Id);

            // Assert
            Assert.That(ready, Is.False);
            Assert.That(await DbContext.StationClips.AnyAsync(), Is.False);
        }

        [Test]
        public async Task GenerateClip_WhenStillBeingMadeAfterAFewMinutes_ShouldLeaveItAlone()
        {
            // Arrange
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Generating, text: null, statusChangedAt: _now.AddMinutes(-4));

            // Act
            var ready = await _service.GenerateClip(clip.Id);

            // Assert
            Assert.That(ready, Is.False);
            _writer.Verify(x => x.WriteLine(It.IsAny<HostLinePrompt>()), Times.Never);
        }

        [Test]
        public async Task GenerateClip_WhenTheAudioIsAlreadySaved_ShouldMarkItReadyWithoutSavingItAgain()
        {
            // Arrange
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Generating, text: "Already written", statusChangedAt: _now.AddMinutes(-15));
            DbContext.StationClipAudio.Add(new StationClipAudio { StationClipId = clip.Id, Data = [1], ContentType = "audio/mpeg" });
            await DbContext.SaveChangesAsync();

            // Act
            var ready = await _service.GenerateClip(clip.Id);

            // Assert
            Assert.That(ready, Is.True);
            Assert.That(await DbContext.StationClipAudio.CountAsync(), Is.EqualTo(1));
            Assert.That((await DbContext.StationClips.AsNoTracking().SingleAsync()).Status, Is.EqualTo(StationClipStatus.Ready));
        }

        [Test]
        public async Task GenerateClip_WhenTheWriterIsDown_ShouldDeleteTheClip()
        {
            // Arrange
            _writer.Setup(x => x.WriteLine(It.IsAny<HostLinePrompt>())).ThrowsAsync(new ExternalServiceException("down"));
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Pending, text: null);

            // Act
            var ready = await _service.GenerateClip(clip.Id);

            // Assert
            Assert.That(ready, Is.False);
            Assert.That(await DbContext.StationClips.AnyAsync(), Is.False);
        }

        [Test]
        public async Task GenerateClip_WhenTheVoiceIsDown_ShouldKeepTheLineForNextTime()
        {
            // Arrange
            _voice.Setup(x => x.Speak(It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(new ExternalServiceException("down"));
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Pending, text: null);

            // Act
            var ready = await _service.GenerateClip(clip.Id);

            // Assert
            Assert.That(ready, Is.False);
            var saved = await DbContext.StationClips.AsNoTracking().SingleAsync();
            Assert.That(saved.Status, Is.EqualTo(StationClipStatus.Pending));
            Assert.That(saved.Text, Is.EqualTo("It's raining in the hallway!"));
        }

        [Test]
        public async Task GenerateClip_WhenTheVoicesAllowanceCantBeRead_ShouldGiveUpWithoutThrowing()
        {
            // Arrange
            _voice.Setup(x => x.CanSpeak()).ThrowsAsync(new ExternalServiceException("down"));
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Pending, text: "Already written");

            // Act
            var ready = await _service.GenerateClip(clip.Id);

            // Assert
            Assert.That(ready, Is.False);
            var saved = await DbContext.StationClips.AsNoTracking().SingleAsync();
            Assert.That(saved.Status, Is.EqualTo(StationClipStatus.Pending));
            Assert.That(saved.Text, Is.EqualTo("Already written"));
            _voice.Verify(x => x.Speak(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task GenerateClip_WhenTheVoiceIsOutOfCharacters_ShouldDeleteTheClipWithoutWritingIt()
        {
            // Arrange
            _voice.Setup(x => x.CanSpeak()).ReturnsAsync(false);
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Pending, text: null);

            // Act
            var ready = await _service.GenerateClip(clip.Id);

            // Assert
            Assert.That(ready, Is.False);
            Assert.That(await DbContext.StationClips.AnyAsync(), Is.False);
            _writer.Verify(x => x.WriteLine(It.IsAny<HostLinePrompt>()), Times.Never);
            _voice.Verify(x => x.Speak(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task GenerateClip_WhenTheClipIsGone_ShouldReturnFalse()
        {
            // Act
            var ready = await _service.GenerateClip(999);

            // Assert
            Assert.That(ready, Is.False);
        }
    }
}
