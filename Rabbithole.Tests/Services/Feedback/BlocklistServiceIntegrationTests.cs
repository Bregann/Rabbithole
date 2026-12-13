using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Services.Feedback;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Feedback
{
    [TestFixture]
    public class BlocklistServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private BlocklistService _blocklistService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _blocklistService = new BlocklistService(DbContext, MockFactory.CreateCurrentUserHelper(_userId).Object);
        }

        [Test]
        public async Task GetBlocklist_ShouldSplitSongsAndArtists()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, _userId, BlockedItemKind.Song, "s-1", "Copper Wire", "The Hollow Sound");
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, _userId, BlockedItemKind.Artist, "ar-1", "The Ada Wren");

            // Act
            var blocklist = await _blocklistService.GetBlocklist();

            // Assert
            Assert.That(blocklist.IsEmpty, Is.False);
            Assert.That(blocklist.SongIds, Is.EquivalentTo(new[] { "s-1" }));
            Assert.That(blocklist.SongKeys, Is.EquivalentTo(new[] { BlocklistExtensions.ToSongMatchKey("The Hollow Sound", "Copper Wire") }));
            Assert.That(blocklist.ArtistIds, Is.EquivalentTo(new[] { "ar-1" }));
            Assert.That(blocklist.ArtistNames, Is.EquivalentTo(new[] { "The Ada Wren".NormaliseArtistName() }));
        }

        [Test]
        public async Task GetBlocklist_ShouldOnlyIncludeTheCurrentUsersItems()
        {
            // Arrange
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, other.Id, BlockedItemKind.Song, "s-1", "Copper Wire", "The Hollow Sound");

            // Act
            var blocklist = await _blocklistService.GetBlocklist();

            // Assert
            Assert.That(blocklist.IsEmpty, Is.True);
        }
    }
}
