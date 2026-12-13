using Hangfire.Common;
using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.DTOs.ListenBrainz;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.ListenBrainz;
using Rabbithole.Domain.Services.WrapUp;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.WrapUp
{
    [TestFixture]
    public class ListenImportServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private static readonly DateTime _now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);

        private Mock<IListenBrainzClient> _listenBrainzClient = null!;
        private List<Job> _jobs = null!;
        private ListenImportService _listenImportService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext, listenBrainzUsername: "rob")).Id;
            _listenBrainzClient = MockFactory.CreateListenBrainzClient();
            _jobs = [];
            _listenImportService = new ListenImportService(DbContext, _listenBrainzClient.Object, MockFactory.CreateBackgroundJobClient(_jobs).Object, MockFactory.CreateTimeProvider(_now).Object);
        }

        private static ListenBrainzListen BrainzListen(DateTime listenedAt, string title = "Harbour Lights", string artist = "The Lowlands", string? album = "Paper Moons", double? durationMs = 214000) => new()
        {
            ListenedAt = new DateTimeOffset(DateTime.SpecifyKind(listenedAt, DateTimeKind.Utc)).ToUnixTimeSeconds(),
            TrackMetadata = new ListenBrainzListenMetadata
            {
                TrackName = title,
                ArtistName = artist,
                ReleaseName = album,
                AdditionalInfo = new ListenBrainzAdditionalInfo { DurationMs = durationMs }
            }
        };

        private void SetUpPage(DateTime before, params ListenBrainzListen[] listens)
        {
            _listenBrainzClient.Setup(x => x.GetListens("rob", before, ListenImportService.PageSize)).ReturnsAsync(listens);
        }

        private Task<DateTime?> GetImportedAt(int userId)
        {
            return DbContext.Users.AsNoTracking().Where(x => x.Id == userId).Select(x => x.ListenBrainzImportedAt).SingleAsync();
        }

        [Test]
        public async Task ImportPendingListens_ShouldQueueOnlyLinkedUsersNotYetImported()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedTestUser(DbContext, "unlinked");
            var imported = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "imported", listenBrainzUsername: "sam");
            imported.ListenBrainzImportedAt = _now;
            await DbContext.SaveChangesAsync();

            // Act
            await _listenImportService.ImportPendingListens();

            // Assert
            Assert.That(_jobs, Has.Count.EqualTo(1));
            Assert.That(_jobs[0].Method.Name, Is.EqualTo("ImportListens"));
            Assert.That(_jobs[0].Args[0], Is.EqualTo(_userId));
        }

        [Test]
        public async Task ImportListens_WhenNoAccountLinked_ShouldImportNothing()
        {
            // Arrange
            var unlinked = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "unlinked");

            // Act
            await _listenImportService.ImportListens(unlinked.Id);

            // Assert
            _listenBrainzClient.Verify(x => x.GetListens(It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<int>()), Times.Never);
            Assert.That(await DbContext.Listens.CountAsync(), Is.Zero);
        }

        [Test]
        public async Task ImportListens_ShouldCopyTheListensAndMarkTheUserImported()
        {
            // Arrange
            var stringly = BrainzListen(new DateTime(2026, 5, 1, 9, 0, 0), "Tidewater", "Marlow Pike", null, durationMs: null);
            stringly.TrackMetadata!.AdditionalInfo!.Duration = 199.6;
            stringly.TrackMetadata.MbidMapping = new ListenBrainzMbidMapping { RecordingMbid = "0b2bd1a5-9c4b-4b8e-8a64-9c41d4f7d1a2" };
            SetUpPage(_now,
                BrainzListen(new DateTime(2026, 6, 1, 20, 0, 0)),
                stringly,
                new ListenBrainzListen { ListenedAt = 1770000000, TrackMetadata = new ListenBrainzListenMetadata { TrackName = " ", ArtistName = "Nobody" } });

            // Act
            await _listenImportService.ImportListens(_userId);

            // Assert
            var listens = await DbContext.Listens.OrderBy(x => x.ListenedAt).ToListAsync();
            Assert.That(listens, Has.Count.EqualTo(2), "a listen with no title is skipped");
            Assert.That(listens[0].Title, Is.EqualTo("Tidewater"));
            Assert.That(listens[0].AlbumName, Is.Null);
            Assert.That(listens[0].DurationSeconds, Is.EqualTo(200));
            Assert.That(listens[0].RecordingMbid, Is.EqualTo("0b2bd1a5-9c4b-4b8e-8a64-9c41d4f7d1a2"));
            Assert.That(listens[0].Source, Is.EqualTo(ListenSource.ListenBrainz));
            Assert.That(listens[1].ListenedAt, Is.EqualTo(new DateTime(2026, 6, 1, 20, 0, 0, DateTimeKind.Utc)));
            Assert.That(listens[1].ArtistName, Is.EqualTo("The Lowlands"));
            Assert.That(listens[1].AlbumName, Is.EqualTo("Paper Moons"));
            Assert.That(listens[1].DurationSeconds, Is.EqualTo(214));
            Assert.That(listens[1].SongId, Is.Null);
            Assert.That(await GetImportedAt(_userId), Is.EqualTo(_now));
        }

        [Test]
        public async Task ImportListens_ShouldPageBackUntilTheStartOfLastYear()
        {
            // Arrange
            var oldestOnFirstPage = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);
            SetUpPage(_now, BrainzListen(new DateTime(2026, 11, 1)), BrainzListen(oldestOnFirstPage));
            SetUpPage(oldestOnFirstPage, BrainzListen(new DateTime(2025, 3, 1)), BrainzListen(new DateTime(2024, 6, 1), "Too old"));

            // Act
            await _listenImportService.ImportListens(_userId);

            // Assert
            var titles = await DbContext.Listens.Select(x => x.Title).ToListAsync();
            Assert.That(titles, Has.Count.EqualTo(3));
            Assert.That(titles, Does.Not.Contain("Too old"));
            _listenBrainzClient.Verify(x => x.GetListens("rob", It.IsAny<DateTime>(), It.IsAny<int>()), Times.Exactly(2));
        }

        [Test]
        public async Task ImportListens_WhenTheUserHasListenedInRabbithole_ShouldOnlyCopyListensFromBefore()
        {
            // Arrange
            var firstRabbitholeListen = new DateTime(2026, 9, 1, 8, 0, 0, DateTimeKind.Utc);
            await TestDatabaseSeedHelper.SeedListen(DbContext, _userId, new DateTime(2026, 10, 1), "Later");
            await TestDatabaseSeedHelper.SeedListen(DbContext, _userId, firstRabbitholeListen, "First in Rabbithole");
            SetUpPage(firstRabbitholeListen, BrainzListen(new DateTime(2026, 8, 1), "Before Rabbithole"));

            // Act
            await _listenImportService.ImportListens(_userId);

            // Assert
            var titles = await DbContext.Listens.OrderBy(x => x.ListenedAt).Select(x => x.Title).ToListAsync();
            Assert.That(titles, Is.EqualTo(new[] { "Before Rabbithole", "First in Rabbithole", "Later" }));
        }

        [Test]
        public async Task ImportListens_WhenImportedBefore_ShouldReplaceTheCopiedListens()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedListen(DbContext, _userId, new DateTime(2026, 2, 1), "Old copy", source: ListenSource.ListenBrainz);
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            await TestDatabaseSeedHelper.SeedListen(DbContext, other.Id, new DateTime(2026, 2, 1), "Someone else's copy", source: ListenSource.ListenBrainz);
            SetUpPage(_now, BrainzListen(new DateTime(2026, 2, 1), "New copy"));

            // Act
            await _listenImportService.ImportListens(_userId);

            // Assert
            var titles = await DbContext.Listens.OrderBy(x => x.Title).Select(x => x.Title).ToListAsync();
            Assert.That(titles, Is.EqualTo(new[] { "New copy", "Someone else's copy" }));
        }

        [Test]
        public async Task ImportListens_WhenListenBrainzHasNoSuchUser_ShouldMarkImportedWithNothingCopied()
        {
            // Arrange
            _listenBrainzClient.Setup(x => x.GetListens("rob", _now, ListenImportService.PageSize)).ReturnsAsync((ListenBrainzListen[]?)null);

            // Act
            await _listenImportService.ImportListens(_userId);

            // Assert
            Assert.That(await DbContext.Listens.CountAsync(), Is.Zero);
            Assert.That(await GetImportedAt(_userId), Is.EqualTo(_now));
        }

        [Test]
        public async Task ImportListens_WhenListenBrainzIsUnreachable_ShouldThrowAndLeaveTheHistoryAlone()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedListen(DbContext, _userId, new DateTime(2026, 2, 1), "Old copy", source: ListenSource.ListenBrainz);
            _listenBrainzClient.Setup(x => x.GetListens("rob", It.IsAny<DateTime>(), It.IsAny<int>())).ThrowsAsync(new ExternalServiceException("Could not reach ListenBrainz (listens)"));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _listenImportService.ImportListens(_userId));
            Assert.That(await DbContext.Listens.Select(x => x.Title).ToListAsync(), Is.EqualTo(new[] { "Old copy" }));
            Assert.That(await GetImportedAt(_userId), Is.Null);
        }

        [Test]
        public async Task ImportListens_WhenTheAccountChangesDuringTheImport_ShouldNotMarkItImported()
        {
            // Arrange: the user links a different account while ListenBrainz is answering
            _listenBrainzClient.Setup(x => x.GetListens("rob", _now, ListenImportService.PageSize))
                .ReturnsAsync(() =>
                {
                    DbContext.Users.Where(x => x.Id == _userId).ExecuteUpdate(setters => setters.SetProperty(x => x.ListenBrainzUsername, "sam"));
                    return [];
                });

            // Act
            await _listenImportService.ImportListens(_userId);

            // Assert
            Assert.That(await GetImportedAt(_userId), Is.Null);
        }
    }
}
