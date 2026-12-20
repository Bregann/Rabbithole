using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Services.Feedback;
using Rabbithole.Domain.Services.Radio;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Radio
{
    [TestFixture]
    public class RadioSongFilterServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private RadioSongFilterService _radioSongFilterService = null!;
        private int _userId;

        private static readonly NavidromeSong Studio = new() { Id = "s-1", Title = "Copper Wire", Artist = "Fine" };
        private static readonly NavidromeSong Live = new() { Id = "s-2", Title = "Copper Wire (Live)", Artist = "Fine" };
        private static readonly NavidromeSong Blocked = new() { Id = "s-3", Title = "Anything", Artist = "Nope", ArtistId = "ar-1" };

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            var currentUserHelper = MockFactory.CreateCurrentUserHelper(_userId).Object;
            _radioSongFilterService = new RadioSongFilterService(DbContext, new BlocklistService(DbContext, currentUserHelper), currentUserHelper);
        }

        [Test]
        public async Task GetFilter_WhenNothingIsLeftOut_ShouldAllowEverySong()
        {
            // Act
            var filter = await _radioSongFilterService.GetFilter();

            // Assert
            Assert.That(filter.SkipLiveSongs, Is.False);
            Assert.That(filter.Blocklist.IsEmpty, Is.True);
            Assert.That(new[] { Studio, Live, Blocked }.All(filter.Allows), Is.True);
        }

        [Test]
        public async Task GetFilter_ShouldLeaveOutBlockedArtists()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, _userId, BlockedItemKind.Artist, "ar-1", "Nope");

            // Act
            var filter = await _radioSongFilterService.GetFilter();

            // Assert
            Assert.That(filter.Allows(Blocked), Is.False);
            Assert.That(filter.Allows(Studio), Is.True);
            Assert.That(filter.Allows(Live), Is.True);
        }

        [Test]
        public async Task GetFilter_WhenTheUserSkipsLiveSongs_ShouldLeaveOutLiveRecordings()
        {
            // Arrange
            await DbContext.Users.Where(x => x.Id == _userId).ExecuteUpdateAsync(x => x.SetProperty(u => u.RadioSkipsLiveSongs, true));

            // Act
            var filter = await _radioSongFilterService.GetFilter();

            // Assert
            Assert.That(filter.SkipLiveSongs, Is.True);
            Assert.That(filter.Allows(Live), Is.False);
            Assert.That(filter.Allows(Studio), Is.True);
        }

        [Test]
        public async Task GetFilter_ShouldOnlyUseTheCurrentUsersSettings()
        {
            // Arrange
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            await DbContext.Users.Where(x => x.Id == other.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.RadioSkipsLiveSongs, true));
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, other.Id, BlockedItemKind.Artist, "ar-1", "Nope");

            // Act
            var filter = await _radioSongFilterService.GetFilter();

            // Assert
            Assert.That(filter.SkipLiveSongs, Is.False);
            Assert.That(filter.Allows(Blocked), Is.True);
        }
    }
}
