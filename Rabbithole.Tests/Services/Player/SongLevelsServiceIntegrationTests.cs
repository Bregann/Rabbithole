using Hangfire.Common;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.Helpers.Loudness;
using Rabbithole.Domain.Interfaces.Api.Player;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Player;
using Rabbithole.Tests.Infrastructure;

namespace Rabbithole.Tests.Services.Player
{
    [TestFixture]
    public class SongLevelsServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private const int UserId = 7;

        private List<Job> _jobs = null!;
        private SongLevelsService _songLevelsService = null!;

        protected override async Task CustomSetUp()
        {
            _jobs = [];
            _songLevelsService = new SongLevelsService(DbContext, MockFactory.CreateUserContextHelper(UserId).Object, new LoudnessQueueHelper(TimeProvider.System),
                MockFactory.CreateBackgroundJobClient(_jobs).Object);

            DbContext.SongLoudness.AddRange(
                new SongLoudness { SongId = "loud", LoudnessLufs = -7.5, CheckedAt = DateTime.UtcNow },
                new SongLoudness { SongId = "unreadable", LoudnessLufs = null, CheckedAt = DateTime.UtcNow },
                new SongLoudness { SongId = "other", LoudnessLufs = -12, CheckedAt = DateTime.UtcNow });
            await DbContext.SaveChangesAsync();
        }

        [Test]
        public async Task GetSongLevels_ShouldReturnTheOnesKnownAndMeasureTheRest()
        {
            // Act
            var result = await _songLevelsService.GetSongLevels(new GetSongLevelsRequest { SongIds = ["loud", "unreadable", "new", "new"], MeasureMissing = true });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Levels.Select(x => (x.SongId, x.LoudnessLufs)), Is.EquivalentTo(new (string, double?)[] { ("loud", -7.5), ("unreadable", null) }));

            var job = _jobs.Single();
            Assert.That(job.Method.Name, Is.EqualTo(nameof(ISongLoudnessService.MeasureSongs)));
            Assert.That(job.Args[0], Is.EqualTo(UserId));
            Assert.That(job.Args[1], Is.EqualTo(new[] { "new" }));
        }

        [Test]
        public async Task GetSongLevels_AskedAgainWhileItsBeingMeasured_ShouldNotQueueItTwice()
        {
            // Arrange
            var request = new GetSongLevelsRequest { SongIds = ["new"], MeasureMissing = true };
            await _songLevelsService.GetSongLevels(request);

            // Act
            await _songLevelsService.GetSongLevels(request);

            // Assert
            Assert.That(_jobs, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task GetSongLevels_WithoutMeasureMissing_ShouldOnlySayWhatsKnown()
        {
            // Act
            var result = await _songLevelsService.GetSongLevels(new GetSongLevelsRequest { SongIds = ["loud", "new"] });

            // Assert
            Assert.That(result.Value.Levels.Select(x => x.SongId), Is.EqualTo(new[] { "loud" }));
            Assert.That(_jobs, Is.Empty);
        }

        [Test]
        public async Task GetSongLevels_ForEpisodesBooksAndHostClips_ShouldLeaveThemAlone()
        {
            // Act
            var result = await _songLevelsService.GetSongLevels(new GetSongLevelsRequest { SongIds = ["episode-1", "bookpart-2", "hostclip-3"], MeasureMissing = true });

            // Assert
            Assert.That(result.Value.Levels, Is.Empty);
            Assert.That(_jobs, Is.Empty);
        }

        [Test]
        public async Task GetSongLevels_ForTooManySongs_ShouldFail()
        {
            // Act
            var result = await _songLevelsService.GetSongLevels(new GetSongLevelsRequest { SongIds = [.. Enumerable.Range(0, SongLevelsService.MaxSongs + 1).Select(x => $"s-{x}")] });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Ask for up to 100 songs at a time"));
        }
    }
}
