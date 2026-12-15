using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Player;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Player
{
    [TestFixture]
    public class RecentPlaysServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private RecentPlaysService _recentPlaysService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _recentPlaysService = new RecentPlaysService(DbContext, _navidromeClient.Object, MockFactory.CreateCurrentUserHelper(_userId).Object);

            _navidromeClient.Setup(x => x.GetAlbum(It.IsAny<NavidromeCredentials>(), "al-1"))
                .ReturnsAsync(new NavidromeAlbum { Id = "al-1", Name = "Blue Lines", Artist = "Massive Attack", Year = 1991, CoverArt = "al-1" });
            _navidromeClient.Setup(x => x.GetPlaylist(It.IsAny<NavidromeCredentials>(), "pl-1"))
                .ReturnsAsync(new NavidromePlaylist { Id = "pl-1", Name = "Chill", SongCount = 12, CoverArt = "pl-1" });
            _navidromeClient.Setup(x => x.GetArtist(It.IsAny<NavidromeCredentials>(), "ar-1"))
                .ReturnsAsync(new NavidromeArtist { Id = "ar-1", Name = "Massive Attack", CoverArt = "ar-1" });
            _navidromeClient.Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), "s-1"))
                .ReturnsAsync(new NavidromeSong { Id = "s-1", Title = "Unfinished Sympathy", Artist = "Massive Attack", CoverArt = "al-1" });
        }

        [TestCase(RecentlyPlayedKind.Album, "al-1", "Blue Lines", "Massive Attack", "1991", "al-1")]
        [TestCase(RecentlyPlayedKind.Playlist, "pl-1", "Chill", "Playlist", "12", "pl-1")]
        [TestCase(RecentlyPlayedKind.Artist, "ar-1", "Massive Attack", "Artist", null, "ar-1")]
        [TestCase(RecentlyPlayedKind.Song, "s-1", "Unfinished Sympathy", "Massive Attack", null, "al-1")]
        [TestCase(RecentlyPlayedKind.Radio, "song:s-1", "Unfinished Sympathy radio", "Radio", null, "al-1")]
        [TestCase(RecentlyPlayedKind.Radio, "album:al-1", "Blue Lines radio", "Radio", "1991", "al-1")]
        [TestCase(RecentlyPlayedKind.Radio, "artist:ar-1", "Massive Attack radio", "Radio", null, "ar-1")]
        public async Task RecordPlay_FirstPlay_ShouldStoreWhatToShow(RecentlyPlayedKind kind, string id, string name, string subtitle, string? meta, string coverArtId)
        {
            // Act
            var result = await _recentPlaysService.RecordPlay(new RecordPlayRequest { Kind = kind, Id = id });

            // Assert
            Assert.That(result.Success, Is.True);
            var play = await DbContext.RecentPlays.SingleAsync();
            Assert.That(play.UserId, Is.EqualTo(_userId));
            Assert.That(play.Kind, Is.EqualTo(kind));
            Assert.That(play.ItemId, Is.EqualTo(id));
            Assert.That(play.Name, Is.EqualTo(name));
            Assert.That(play.Subtitle, Is.EqualTo(subtitle));
            Assert.That(play.Meta, Is.EqualTo(meta));
            Assert.That(play.CoverArtId, Is.EqualTo(coverArtId));
            Assert.That(play.PlayedAt, Is.EqualTo(DateTime.UtcNow).Within(TimeSpan.FromMinutes(1)));
        }

        [Test]
        public async Task RecordPlay_PlayedBefore_ShouldMoveItToNow()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, _userId, RecentlyPlayedKind.Album, "al-1", "Old name", DateTime.UtcNow.AddDays(-3));

            // Act
            var result = await _recentPlaysService.RecordPlay(new RecordPlayRequest { Kind = RecentlyPlayedKind.Album, Id = "al-1" });

            // Assert
            Assert.That(result.Success, Is.True);
            DbContext.ChangeTracker.Clear();
            var play = await DbContext.RecentPlays.SingleAsync();
            Assert.That(play.Name, Is.EqualTo("Blue Lines"));
            Assert.That(play.PlayedAt, Is.EqualTo(DateTime.UtcNow).Within(TimeSpan.FromMinutes(1)));
        }

        [Test]
        public async Task RecordPlay_TheSameIdAsAnotherKind_ShouldBeASeparatePlay()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, _userId, RecentlyPlayedKind.Song, "s-1", "Unfinished Sympathy", DateTime.UtcNow.AddDays(-1));

            // Act
            await _recentPlaysService.RecordPlay(new RecordPlayRequest { Kind = RecentlyPlayedKind.Radio, Id = "song:s-1" });

            // Assert
            Assert.That(await DbContext.RecentPlays.CountAsync(), Is.EqualTo(2));
        }

        [Test]
        public async Task RecordPlay_ShouldKeepTheNewestFiftyPerUser()
        {
            // Arrange
            for (var i = 0; i < 50; i++)
            {
                await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, _userId, RecentlyPlayedKind.Song, $"old-{i}", $"Old {i}", DateTime.UtcNow.AddHours(-1 - i));
            }

            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, other.Id, RecentlyPlayedKind.Song, "theirs", "Theirs", DateTime.UtcNow.AddYears(-1));

            // Act
            await _recentPlaysService.RecordPlay(new RecordPlayRequest { Kind = RecentlyPlayedKind.Album, Id = "al-1" });

            // Assert
            var mine = await DbContext.RecentPlays.Where(x => x.UserId == _userId).Select(x => x.ItemId).ToArrayAsync();
            Assert.That(mine, Has.Length.EqualTo(50));
            Assert.That(mine, Does.Contain("al-1"));
            Assert.That(mine, Does.Not.Contain("old-49"));
            Assert.That(await DbContext.RecentPlays.AnyAsync(x => x.UserId == other.Id), Is.True);
        }

        [TestCase(RecentlyPlayedKind.Album, "missing")]
        [TestCase(RecentlyPlayedKind.Playlist, "missing")]
        [TestCase(RecentlyPlayedKind.Artist, "missing")]
        [TestCase(RecentlyPlayedKind.Song, "missing")]
        [TestCase(RecentlyPlayedKind.Radio, "song:missing")]
        public async Task RecordPlay_WhenNotInTheLibrary_ShouldReturnNotFound(RecentlyPlayedKind kind, string id)
        {
            // Act
            var result = await _recentPlaysService.RecordPlay(new RecordPlayRequest { Kind = kind, Id = id });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo($"{kind} not found"));
            Assert.That(await DbContext.RecentPlays.AnyAsync(), Is.False);
        }

        [TestCase("s-1")]
        [TestCase("genre:s-1")]
        [TestCase("song:")]
        [TestCase(":s-1")]
        public async Task RecordPlay_WhenRadioSeedIsMalformed_ShouldReturnNotFound(string seed)
        {
            // Act
            var result = await _recentPlaysService.RecordPlay(new RecordPlayRequest { Kind = RecentlyPlayedKind.Radio, Id = seed });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Radio not found"));
        }
    }
}
