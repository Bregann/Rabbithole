using Hangfire.Common;
using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Helpers.Stations;
using Rabbithole.Domain.Interfaces.Helpers.Stations;
using Rabbithole.Domain.Services.Stations;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Stations
{
    [TestFixture]
    public class StationClipServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private static readonly DateTime _now = new(2026, 12, 19, 9, 0, 0, DateTimeKind.Utc);

        private Mock<IStationScheduleHelper> _scheduleHelper = null!;
        private StationVoicePauseHelper _voicePause = null!;
        private List<Job> _jobs = null!;

        protected override Task CustomSetUp()
        {
            _scheduleHelper = new Mock<IStationScheduleHelper>();
            _voicePause = new StationVoicePauseHelper();
            _jobs = [];
            return Task.CompletedTask;
        }

        private StationClipService CreateService(string voiceId = "voice-1") => new(
            DbContext,
            _scheduleHelper.Object,
            new StationHostSettingsHelper(MockFactory.CreateEnvironmentalSettingHelper(new()
            {
                [EnvironmentalSettingEnum.ElevenLabsVoiceId] = voiceId,
                [EnvironmentalSettingEnum.StationHostName] = "Dougie"
            }).Object),
            MockFactory.CreateBackgroundJobClient(_jobs).Object,
            _voicePause,
            MockFactory.CreateTimeProvider(_now).Object);

        private static StationSongs Station(int count) => new()
        {
            Name = "Rock Radio",
            Key = "genre:rock",
            Songs = [.. Enumerable.Range(0, count).Select(i => new NavidromeSong { Id = $"s-{i}", Title = $"Song {i}", Artist = "AC/DC" })]
        };

        private void PlanSlots(params StationBreakSlot[] slots)
        {
            _scheduleHelper.Setup(x => x.PlanBreaks(It.IsAny<StationSongs>(), It.IsAny<bool>(), It.IsAny<DateTime>())).Returns(slots);
        }

        private static StationBreakSlot Slot(int index, StationSegment segment = StationSegment.Bit, string subject = "weather") =>
            new() { BeforeSongIndex = index, Segment = segment, Subject = subject, SubjectName = subject };

        [Test]
        public async Task AddHostBreaks_WhenThePoolIsntFull_ShouldPlanANewClipAndMakeItInTheBackground()
        {
            // Arrange
            PlanSlots(Slot(2, StationSegment.UpNext, "acdc"));

            // Act
            var items = await CreateService().AddHostBreaks(Station(4), false, null);

            // Assert
            var clip = await DbContext.StationClips.SingleAsync();
            Assert.That(clip.Status, Is.EqualTo(StationClipStatus.Pending));
            Assert.That(clip.Segment, Is.EqualTo(StationSegment.UpNext));
            Assert.That(clip.VoiceId, Is.EqualTo("voice-1"));
            Assert.That(clip.CreatedAt, Is.EqualTo(_now));

            Assert.That(items.Select(x => x.Id), Is.EqualTo(new[] { "s-0", "s-1", clip.Id.ToHostClipMediaId(), "s-2", "s-3" }));
            var hostItem = items[2];
            Assert.That(hostItem.Kind, Is.EqualTo(MediaKind.HostClip));
            Assert.That(hostItem.Title, Is.EqualTo("Coming up: acdc"));
            Assert.That(hostItem.ArtistName, Is.EqualTo("Dougie"));
            Assert.That(hostItem.AlbumName, Is.EqualTo("Rock Radio"));

            Assert.That(_jobs.Single().Method.Name, Is.EqualTo("GenerateClip"));
            Assert.That(_jobs.Single().Args[0], Is.EqualTo(clip.Id));
        }

        [Test]
        public async Task AddHostBreaks_WhenThePoolIsFull_ShouldReuseAReadyClipAndMakeNothing()
        {
            // Arrange
            var clips = new List<int>();
            for (var i = 0; i < 3; i++)
            {
                clips.Add((await TestDatabaseSeedHelper.SeedStationClip(DbContext, StationSegment.Bit, "weather")).Id);
            }

            PlanSlots(Slot(1));

            // Act
            var items = await CreateService().AddHostBreaks(Station(3), false, null);

            // Assert
            Assert.That(await DbContext.StationClips.CountAsync(), Is.EqualTo(3));
            Assert.That(items[1].Id.TryGetHostClipId(out var clipId), Is.True);
            Assert.That(clips, Does.Contain(clipId));
            Assert.That(items[1].Title, Is.EqualTo("The weather"));
            Assert.That(items[1].DurationSeconds, Is.EqualTo(6));
            Assert.That(_jobs, Is.Empty);
        }

        [Test]
        public async Task AddHostBreaks_WhenThePoolGotALineToday_ShouldReuseItRatherThanPlanAnother()
        {
            // Arrange
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, StationSegment.Bit, "weather", statusChangedAt: _now.AddHours(-3));
            PlanSlots(Slot(1));

            // Act
            var items = await CreateService().AddHostBreaks(Station(3), false, null);

            // Assert
            Assert.That(await DbContext.StationClips.CountAsync(), Is.EqualTo(1));
            Assert.That(items[1].Id, Is.EqualTo(clip.Id.ToHostClipMediaId()));
            Assert.That(_jobs, Is.Empty);
        }

        [Test]
        public async Task AddHostBreaks_WhenThePoolsNewestLineIsADayOld_ShouldPlanAnother()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedStationClip(DbContext, StationSegment.Bit, "weather", statusChangedAt: _now.AddDays(-2));
            PlanSlots(Slot(1));

            // Act
            await CreateService().AddHostBreaks(Station(3), false, null);

            // Assert
            Assert.That(await DbContext.StationClips.CountAsync(), Is.EqualTo(2));
            Assert.That(_jobs, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task AddHostBreaks_WhenTheVoiceIsResting_ShouldOnlyReuseReadyClips()
        {
            // Arrange
            _voicePause.PauseUntil(_now.AddDays(3), "out of characters");
            var ready = await TestDatabaseSeedHelper.SeedStationClip(DbContext, StationSegment.Bit, "weather", statusChangedAt: _now.AddDays(-5));
            PlanSlots(Slot(1), Slot(2, StationSegment.UpNext, "acdc"));

            // Act
            var items = await CreateService().AddHostBreaks(Station(3), false, null);

            // Assert: the weather line is reused, and AC/DC, with nothing ready, gets no break
            Assert.That(items.Select(x => x.Id), Is.EqualTo(new[] { "s-0", ready.Id.ToHostClipMediaId(), "s-1", "s-2" }));
            Assert.That(await DbContext.StationClips.CountAsync(), Is.EqualTo(1));
            Assert.That(_jobs, Is.Empty);
        }

        [Test]
        public async Task AddHostBreaks_ShouldNotPlayTheSameClipTwiceInABatch()
        {
            // Arrange
            for (var i = 0; i < 3; i++)
            {
                await TestDatabaseSeedHelper.SeedStationClip(DbContext, StationSegment.Bit, "weather");
            }

            PlanSlots(Slot(1), Slot(3), Slot(5), Slot(7));

            // Act
            var items = await CreateService().AddHostBreaks(Station(8), false, null);

            // Assert: three clips in the pool, so the fourth break is skipped
            var hostIds = items.Where(x => x.Kind == MediaKind.HostClip).Select(x => x.Id).ToArray();
            Assert.That(hostIds, Has.Length.EqualTo(3));
            Assert.That(hostIds, Is.Unique);
        }

        [Test]
        public async Task AddHostBreaks_ShouldOnlyReuseClipsInTheCurrentVoice()
        {
            // Arrange
            for (var i = 0; i < 3; i++)
            {
                await TestDatabaseSeedHelper.SeedStationClip(DbContext, StationSegment.Bit, "weather", voiceId: "old-voice");
            }

            PlanSlots(Slot(1));

            // Act
            await CreateService().AddHostBreaks(Station(3), false, null);

            // Assert
            Assert.That(await DbContext.StationClips.CountAsync(x => x.VoiceId == "voice-1"), Is.EqualTo(1));
            Assert.That(_jobs, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task AddHostBreaks_WhenOpeningWithAReadyIdent_ShouldPlayItFirst()
        {
            // Arrange
            var ident = await TestDatabaseSeedHelper.SeedStationClip(DbContext, StationSegment.Ident, "genre:rock");
            PlanSlots(Slot(0, StationSegment.Ident, "genre:rock"));

            // Act
            var items = await CreateService().AddHostBreaks(Station(3), true, null);

            // Assert
            Assert.That(items[0].Id, Is.EqualTo(ident.Id.ToHostClipMediaId()));
            Assert.That(items[0].Title, Is.EqualTo("genre:rock"));
            Assert.That(_jobs, Is.Empty);
        }

        [Test]
        public async Task AddHostBreaks_WhenOpeningWithNoReadyIdent_ShouldPlanOneAfterTheFirstSong()
        {
            // Arrange
            PlanSlots(Slot(0, StationSegment.Ident, "genre:rock"));

            // Act
            var items = await CreateService().AddHostBreaks(Station(3), true, null);

            // Assert
            var clip = await DbContext.StationClips.SingleAsync();
            Assert.That(items.Select(x => x.Id), Is.EqualTo(new[] { "s-0", clip.Id.ToHostClipMediaId(), "s-1", "s-2" }));
            Assert.That(_jobs, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task AddHostBreaks_WhenTheHostIsOff_ShouldReturnJustTheSongs()
        {
            // Arrange
            PlanSlots(Slot(1));

            // Act
            var items = await CreateService("").AddHostBreaks(Station(3), true, null);

            // Assert
            Assert.That(items.Select(x => x.Id), Is.EqualTo(new[] { "s-0", "s-1", "s-2" }));
            Assert.That(await DbContext.StationClips.AnyAsync(), Is.False);
            _scheduleHelper.Verify(x => x.PlanBreaks(It.IsAny<StationSongs>(), It.IsAny<bool>(), It.IsAny<DateTime>()), Times.Never);
        }

        [Test]
        public async Task AddHostBreaks_ShouldPlanInTheListenersTime()
        {
            // Arrange
            PlanSlots();

            // Act
            await CreateService().AddHostBreaks(Station(3), false, "America/New_York");

            // Assert: 09:00 UTC is 04:00 in New York in December
            _scheduleHelper.Verify(x => x.PlanBreaks(It.IsAny<StationSongs>(), false, new DateTime(2026, 12, 19, 4, 0, 0)), Times.Once);
        }
    }
}
