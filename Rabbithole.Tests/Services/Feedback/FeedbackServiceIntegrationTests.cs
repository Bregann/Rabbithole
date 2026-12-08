using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Feedback;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Feedback
{
    [TestFixture]
    public class FeedbackServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private FeedbackService _feedbackService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _feedbackService = CreateService(_userId);
        }

        private FeedbackService CreateService(int userId) =>
            new(DbContext, _navidromeClient.Object, MockFactory.CreateCurrentUserHelper(userId).Object, TimeProvider.System);

        private void SetUpSong(string id, string title, string artist) =>
            _navidromeClient
                .Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), id))
                .ReturnsAsync(new NavidromeSong { Id = id, Title = title, Artist = artist, ArtistId = "ar-1" });

        [Test]
        public async Task BlockSong_ShouldStoreTheSongWithItsMatchKey()
        {
            // Arrange
            SetUpSong("s-1", "Copper Wire", "The Hollow Sound");

            // Act
            var result = await _feedbackService.BlockSong(new() { SongId = "s-1" });

            // Assert
            Assert.That(result.Success, Is.True);
            var item = await DbContext.BlockedItems.SingleAsync();
            Assert.That(item.UserId, Is.EqualTo(_userId));
            Assert.That(item.Kind, Is.EqualTo(BlockedItemKind.Song));
            Assert.That(item.NavidromeId, Is.EqualTo("s-1"));
            Assert.That(item.Name, Is.EqualTo("Copper Wire"));
            Assert.That(item.ArtistName, Is.EqualTo("The Hollow Sound"));
            Assert.That(item.MatchKey, Is.EqualTo(BlocklistExtensions.ToSongMatchKey("The Hollow Sound", "Copper Wire")));
            Assert.That(item.CreatedAt.Kind, Is.EqualTo(DateTimeKind.Utc));
        }

        [Test]
        public async Task BlockSong_WhenAlreadyBlocked_ShouldKeepOneRow()
        {
            // Arrange
            SetUpSong("s-1", "Copper Wire", "The Hollow Sound");
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, _userId, BlockedItemKind.Song, "s-1", "Copper Wire", "The Hollow Sound");

            // Act
            var result = await _feedbackService.BlockSong(new() { SongId = "s-1" });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(await DbContext.BlockedItems.CountAsync(), Is.EqualTo(1));
        }

        [Test]
        public async Task BlockSong_WhenSongMissing_ShouldReturnNotFound()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), "missing")).ReturnsAsync((NavidromeSong?)null);

            // Act
            var result = await _feedbackService.BlockSong(new() { SongId = "missing" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Song not found"));
            Assert.That(await DbContext.BlockedItems.AnyAsync(), Is.False);
        }

        [Test]
        public async System.Threading.Tasks.Task BlockSong_WhenNavidromeIsUnreachable_ShouldThrowExternalServiceException()
        {
            // Arrange
            _navidromeClient
                .Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), "s-1"))
                .ThrowsAsync(new ExternalServiceException("Navidrome is unreachable"));
            await

                        // Act & Assert
                        Assert.ThrowsAsync<ExternalServiceException>(() => _feedbackService.BlockSong(new() { SongId = "s-1" }));
        }

        [Test]
        public async Task BlockArtist_ShouldStoreTheArtistWithItsNormalisedName()
        {
            // Arrange
            _navidromeClient
                .Setup(x => x.GetArtist(It.IsAny<NavidromeCredentials>(), "ar-1"))
                .ReturnsAsync(new NavidromeArtist { Id = "ar-1", Name = "The Hollow Sound" });

            // Act
            var result = await _feedbackService.BlockArtist(new() { ArtistId = "ar-1" });

            // Assert
            Assert.That(result.Success, Is.True);
            var item = await DbContext.BlockedItems.SingleAsync();
            Assert.That(item.Kind, Is.EqualTo(BlockedItemKind.Artist));
            Assert.That(item.Name, Is.EqualTo("The Hollow Sound"));
            Assert.That(item.ArtistName, Is.Null);
            Assert.That(item.MatchKey, Is.EqualTo("The Hollow Sound".NormaliseArtistName()));
        }

        [Test]
        public async Task BlockArtist_WhenArtistMissing_ShouldReturnNotFound()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetArtist(It.IsAny<NavidromeCredentials>(), "missing")).ReturnsAsync((NavidromeArtist?)null);

            // Act
            var result = await _feedbackService.BlockArtist(new() { ArtistId = "missing" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Artist not found"));
        }

        [Test]
        public async Task Unblock_ShouldRemoveTheItem()
        {
            // Arrange
            var item = await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, _userId, BlockedItemKind.Artist, "ar-1", "The Hollow Sound");

            // Act
            var result = await _feedbackService.Unblock(new() { BlockedItemId = item.Id });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(await DbContext.BlockedItems.AnyAsync(), Is.False);
        }

        [Test]
        public async Task Unblock_WhenItemBelongsToSomeoneElse_ShouldReturnNotFound()
        {
            // Arrange
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            var item = await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, other.Id, BlockedItemKind.Artist, "ar-1", "The Hollow Sound");

            // Act
            var result = await _feedbackService.Unblock(new() { BlockedItemId = item.Id });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("That's not in your Not for me list"));
            Assert.That(await DbContext.BlockedItems.CountAsync(), Is.EqualTo(1));
        }

        [Test]
        public async Task GetBlocked_ShouldListTheUsersItemsNewestFirst()
        {
            // Arrange
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, _userId, BlockedItemKind.Song, "s-1", "Copper Wire", "The Hollow Sound",
                new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, _userId, BlockedItemKind.Artist, "ar-2", "Ada Wren",
                createdAt: new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc));
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, other.Id, BlockedItemKind.Artist, "ar-3", "Juno Grey");

            // Act
            var blocked = await _feedbackService.GetBlocked();

            // Assert
            Assert.That(blocked.Items.Select(x => x.Name), Is.EqualTo(new[] { "Ada Wren", "Copper Wire" }));
            Assert.That(blocked.Items[0].Kind, Is.EqualTo(BlockedItemKind.Artist));
            Assert.That(blocked.Items[1].ArtistName, Is.EqualTo("The Hollow Sound"));
            Assert.That(blocked.Items[1].NavidromeId, Is.EqualTo("s-1"));
        }
    }
}
