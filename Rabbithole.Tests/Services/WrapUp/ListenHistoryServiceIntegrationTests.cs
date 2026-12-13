using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.Services.WrapUp;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.WrapUp
{
    [TestFixture]
    public class ListenHistoryServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private ListenHistoryService _listenHistoryService = null!;
        private User _user = null!;

        protected override async Task CustomSetUp()
        {
            _user = await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _listenHistoryService = new ListenHistoryService(DbContext, MockFactory.CreateCurrentUserHelper(_user.Id).Object);
        }

        [Test]
        public async Task GetYears_ShouldCountListensPerYearNewestFirst()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedListen(DbContext, _user.Id, new DateTime(2025, 6, 1));
            await TestDatabaseSeedHelper.SeedListen(DbContext, _user.Id, new DateTime(2026, 2, 1));
            await TestDatabaseSeedHelper.SeedListen(DbContext, _user.Id, new DateTime(2026, 3, 1));
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            await TestDatabaseSeedHelper.SeedListen(DbContext, other.Id, new DateTime(2024, 1, 5));

            // Act
            var years = await _listenHistoryService.GetYears(TimeZoneInfo.Utc);

            // Assert
            Assert.That(years.Select(x => x.Year), Is.EqualTo(new[] { 2026, 2025 }));
            Assert.That(years.Select(x => x.ListenCount), Is.EqualTo(new[] { 2, 1 }));
        }

        [Test]
        public async Task GetYears_ShouldCountYearsInTheTimeZone()
        {
            // Arrange: 20:00 UTC on New Year's Eve is already next year in Tokyo
            await TestDatabaseSeedHelper.SeedListen(DbContext, _user.Id, new DateTime(2025, 12, 31, 20, 0, 0));

            // Act
            var years = await _listenHistoryService.GetYears(TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo"));

            // Assert
            Assert.That(years.Single().Year, Is.EqualTo(2026));
        }

        [Test]
        public async Task GetYears_WhenNoListens_ShouldReturnEmpty()
        {
            // Act
            var years = await _listenHistoryService.GetYears(TimeZoneInfo.Utc);

            // Assert
            Assert.That(years, Is.Empty);
        }

        [Test]
        public async Task GetListens_ShouldReturnOnlyTheUsersListensInTheYearOldestFirst()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedListen(DbContext, _user.Id, new DateTime(2025, 12, 31, 23, 59, 0), "Last year");
            await TestDatabaseSeedHelper.SeedListen(DbContext, _user.Id, new DateTime(2026, 7, 1), "Summer", songId: "s-2", albumId: "al-2", artistId: "ar-2");
            await TestDatabaseSeedHelper.SeedListen(DbContext, _user.Id, new DateTime(2026, 1, 1), "New Year");
            await TestDatabaseSeedHelper.SeedListen(DbContext, _user.Id, new DateTime(2027, 1, 1), "Next year");
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            await TestDatabaseSeedHelper.SeedListen(DbContext, other.Id, new DateTime(2026, 5, 1), "Someone else's");

            // Act
            var listens = await _listenHistoryService.GetListens(2026, TimeZoneInfo.Utc);

            // Assert
            Assert.That(listens.Select(x => x.Title), Is.EqualTo(new[] { "New Year", "Summer" }));
            Assert.That(listens[1].SongId, Is.EqualTo("s-2"));
            Assert.That(listens[1].AlbumId, Is.EqualTo("al-2"));
            Assert.That(listens[1].ArtistId, Is.EqualTo("ar-2"));
            Assert.That(listens[1].DurationSeconds, Is.EqualTo(180));
        }

        [Test]
        public async Task GetListens_ShouldStartTheYearAtMidnightInTheTimeZone()
        {
            // Arrange: 23:00 UTC on 31 December is 1 January in Berlin
            await TestDatabaseSeedHelper.SeedListen(DbContext, _user.Id, new DateTime(2025, 12, 31, 23, 0, 0), "Berlin New Year");

            // Act
            var berlin = await _listenHistoryService.GetListens(2026, TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin"));
            var utc = await _listenHistoryService.GetListens(2026, TimeZoneInfo.Utc);

            // Assert
            Assert.That(berlin.Select(x => x.Title), Is.EqualTo(new[] { "Berlin New Year" }));
            Assert.That(utc, Is.Empty);
        }

        [Test]
        public async Task IsImportingListenBrainz_WhenLinkedAndNotImported_ShouldReturnTrue()
        {
            // Arrange
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "linked", listenBrainzUsername: "rob");
            var service = new ListenHistoryService(DbContext, MockFactory.CreateCurrentUserHelper(user.Id).Object);

            // Act
            var importing = await service.IsImportingListenBrainz();

            // Assert
            Assert.That(importing, Is.True);
        }

        [Test]
        public async Task IsImportingListenBrainz_WhenImported_ShouldReturnFalse()
        {
            // Arrange
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "linked", listenBrainzUsername: "rob");
            user.ListenBrainzImportedAt = DateTime.UtcNow;
            await DbContext.SaveChangesAsync();
            var service = new ListenHistoryService(DbContext, MockFactory.CreateCurrentUserHelper(user.Id).Object);

            // Act
            var importing = await service.IsImportingListenBrainz();

            // Assert
            Assert.That(importing, Is.False);
        }

        [Test]
        public async Task IsImportingListenBrainz_WhenNotLinked_ShouldReturnFalse()
        {
            // Act
            var importing = await _listenHistoryService.IsImportingListenBrainz();

            // Assert
            Assert.That(importing, Is.False);
        }
    }
}
