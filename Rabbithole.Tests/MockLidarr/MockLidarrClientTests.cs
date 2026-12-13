using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.MockLidarr;
using Rabbithole.Tests.Infrastructure;

namespace Rabbithole.Tests.MockLidarr
{
    [TestFixture]
    public class MockLidarrClientTests
    {
        private TestTimeProvider _timeProvider = null!;
        private MockLidarrClient _client = null!;

        [SetUp]
        public void SetUp()
        {
            _timeProvider = new TestTimeProvider(new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero));
            _client = new MockLidarrClient(_timeProvider);
        }

        private async Task<LidarrAlbum> AddAlbum(string term, bool search)
        {
            var lookup = (await _client.LookupAlbums(term)).First();
            lookup.AddOptions = new LidarrAlbumAddOptions { SearchForNewAlbum = search };
            return await _client.AddAlbum(lookup);
        }

        [Test]
        public async Task AddArtist_Unmonitored_ShouldListTheirAlbumsWithoutDownloadingAny()
        {
            // Arrange
            var lookup = (await _client.LookupArtists("cinder")).Single();
            lookup.Monitored = false;
            lookup.AddOptions = new LidarrArtistAddOptions { Monitor = "none" };

            // Act
            var added = await _client.AddArtist(lookup);
            var albums = await _client.GetArtistAlbums(added.Id);
            _timeProvider.Advance(TimeSpan.FromMinutes(5));
            var queue = await _client.GetQueue();

            // Assert
            Assert.That(added.Monitored, Is.False);
            Assert.That(added.Added, Is.Not.Null);
            Assert.That(albums, Has.Length.EqualTo(2));
            Assert.That(albums.All(x => !x.Monitored), Is.True);
            Assert.That(queue.Where(x => x.ArtistId == added.Id), Is.Empty);
        }

        [Test]
        public async Task SetArtistMonitored_ShouldChangeOnlyWhatIsGiven()
        {
            // Arrange
            var lookup = (await _client.LookupArtists("cinder")).Single();
            var added = await _client.AddArtist(lookup);

            // Act
            await _client.SetArtistMonitored(added.Id, true, "all");
            await _client.SetArtistMonitored(added.Id, true, null);
            var artist = await _client.GetArtist(added.Id);

            // Assert
            Assert.That(artist!.Monitored, Is.True);
            Assert.That(artist.MonitorNewItems, Is.EqualTo("all"));
        }

        [Test]
        public async Task LookupArtists_ShouldFindByNameOrForeignId()
        {
            // Act
            var byName = await _client.LookupArtists("cinder");
            var byId = await _client.LookupArtists($"lidarr:{byName[0].ForeignArtistId}");

            // Assert
            Assert.That(byName.Single().ArtistName, Is.EqualTo("Cinder Coast"));
            Assert.That(byId.Single().ArtistName, Is.EqualTo("Cinder Coast"));
            Assert.That(byName[0].RemotePoster, Does.StartWith("data:image/svg+xml"));
        }

        [Test]
        public async Task GetAlbumByForeignId_ShouldKnowTheLibraryAsImported()
        {
            // Arrange
            var lookup = (await _client.LookupAlbums("Glass Harbour")).Single();

            // Act
            var album = await _client.GetAlbumByForeignId(lookup.ForeignAlbumId);

            // Assert
            Assert.That(album, Is.Not.Null);
            Assert.That(album!.Statistics!.TrackFileCount, Is.EqualTo(album.Statistics.TrackCount));
        }

        [Test]
        public async Task GetAlbumByForeignId_ForAnAlbumNotInTheLibrary_ShouldReturnNull()
        {
            // Arrange
            var lookup = (await _client.LookupAlbums("Afterglow Avenue")).Single();

            // Act
            var album = await _client.GetAlbumByForeignId(lookup.ForeignAlbumId);

            // Assert
            Assert.That(album, Is.Null);
        }

        [Test]
        public async Task AddAlbum_WithSearch_ShouldDownloadThenImport()
        {
            // Arrange
            var album = await AddAlbum("Afterglow Avenue", search: true);

            // Act / Assert: waiting for the automatic search
            Assert.That(await _client.GetQueue(), Is.Empty);

            _timeProvider.Advance(TimeSpan.FromSeconds(25));
            var queued = (await _client.GetQueue()).Single();
            Assert.That(queued.AlbumId, Is.EqualTo(album.Id));
            Assert.That(queued.Sizeleft, Is.LessThan(queued.Size));

            _timeProvider.Advance(TimeSpan.FromMinutes(1));
            Assert.That(await _client.GetQueue(), Is.Empty);
            var imported = (await _client.GetAlbums([album.Id])).Single();
            Assert.That(imported.Statistics!.TrackFileCount, Is.EqualTo(11));
            Assert.That((await _client.GetAlbumHistory(album.ArtistId, album.Id))[0].EventType, Is.EqualTo("downloadImported"));
        }

        [Test]
        public async Task AddAlbum_WithoutSearch_ShouldWaitForAReleaseToBeChosen()
        {
            // Arrange
            var album = await AddAlbum("Afterglow Avenue", search: false);

            // Act
            _timeProvider.Advance(TimeSpan.FromMinutes(5));

            // Assert
            Assert.That(await _client.GetQueue(), Is.Empty);
            Assert.That(await _client.GetAlbumHistory(album.ArtistId, album.Id), Is.Empty);
        }

        [Test]
        public async Task GetReleases_ShouldMixSoulseekTorrentAndUsenet()
        {
            // Arrange
            var album = await AddAlbum("Afterglow Avenue", search: false);

            // Act
            var releases = await _client.GetReleases(album.Id);

            // Assert
            Assert.That(releases.Select(x => x.Protocol).Distinct(), Is.EquivalentTo(new[] { "SoulseekDownloadProtocol", "TorrentDownloadProtocol", "UsenetDownloadProtocol" }));
            Assert.That(releases.Any(x => x.Rejected), Is.True);
            Assert.That(releases.Select(x => x.Guid).Distinct().Count(), Is.EqualTo(releases.Length));
        }

        [Test]
        public async Task GrabRelease_ShouldDownloadTheChosenRelease()
        {
            // Arrange
            var album = await AddAlbum("Afterglow Avenue", search: false);
            var release = (await _client.GetReleases(album.Id))[1];

            // Act
            var grabbed = await _client.GrabRelease(release.Guid, release.IndexerId);

            // Assert
            Assert.That(grabbed, Is.True);
            Assert.That((await _client.GetQueue()).Single().Title, Is.EqualTo(release.Title));
        }

        [Test]
        public async Task GrabRelease_AfterThirtyMinutes_ShouldHaveExpired()
        {
            // Arrange
            var album = await AddAlbum("Afterglow Avenue", search: false);
            var release = (await _client.GetReleases(album.Id))[0];
            _timeProvider.Advance(TimeSpan.FromMinutes(31));

            // Act
            var grabbed = await _client.GrabRelease(release.Guid, release.IndexerId);

            // Assert
            Assert.That(grabbed, Is.False);
        }

        [Test]
        public async Task GrabRelease_ForTheFailingAlbum_ShouldEndInAFailedDownload()
        {
            // Arrange
            var album = await AddAlbum("Velvet Static", search: true);

            // Act
            _timeProvider.Advance(TimeSpan.FromMinutes(2));

            // Assert
            var latest = (await _client.GetAlbumHistory(album.ArtistId, album.Id))[0];
            Assert.That(latest.EventType, Is.EqualTo("downloadFailed"));
            Assert.That(latest.Data["message"], Is.Not.Empty);
            Assert.That((await _client.GetAlbums([album.Id])).Single().Statistics!.TrackFileCount, Is.Zero);
        }

        [Test]
        public async Task AddArtist_WithLatest_ShouldAddAndDownloadTheirNewestAlbum()
        {
            // Arrange
            var lookup = (await _client.LookupArtists("Mara Lune")).Single();
            lookup.AddOptions = new LidarrArtistAddOptions { Monitor = "latest", SearchForMissingAlbums = true };

            // Act
            var artist = await _client.AddArtist(lookup);
            _timeProvider.Advance(TimeSpan.FromMinutes(2));

            // Assert
            Assert.That(artist.Id, Is.GreaterThan(0));
            Assert.That((await _client.GetArtistByForeignId(lookup.ForeignArtistId))!.Statistics!.TrackFileCount, Is.EqualTo(12));
        }

        [Test]
        public async Task GetRootFoldersAndProfiles_ShouldEachHaveOne()
        {
            // Assert
            Assert.That((await _client.GetRootFolders()).Single().Path, Is.EqualTo("/music"));
            Assert.That(await _client.GetQualityProfiles(), Is.Not.Empty);
            Assert.That(await _client.GetMetadataProfiles(), Is.Not.Empty);
        }
        [Test]
        public async Task AddArtist_WithAll_ShouldDownloadEveryAlbum()
        {
            // Arrange
            var lookup = (await _client.LookupArtists("Mara Lune")).Single();
            lookup.AddOptions = new LidarrArtistAddOptions { Monitor = "all", SearchForMissingAlbums = true };

            // Act
            var artist = await _client.AddArtist(lookup);
            _timeProvider.Advance(TimeSpan.FromMinutes(2));

            // Assert
            var statistics = (await _client.GetArtist(artist.Id))!.Statistics!;
            Assert.That(statistics.TrackCount, Is.EqualTo(14));
            Assert.That(statistics.TrackFileCount, Is.EqualTo(14));
            Assert.That((await _client.GetArtistAlbums(artist.Id)).Length, Is.EqualTo(2));
        }

        [Test]
        public async Task GetArtistAlbums_ForAnArtistInTheLibrary_ShouldIncludeTheAlbumsNotMonitored()
        {
            // Arrange
            var artist = (await _client.GetArtistByForeignId((await _client.LookupArtists("The Lowlands")).Single().ForeignArtistId))!;

            // Act
            var albums = await _client.GetArtistAlbums(artist.Id);

            // Assert
            Assert.That(albums.Select(x => x.Title), Is.EquivalentTo(new[] { "Paper Moons", "Small Hours", "Tidewater EP", "Lighthouse Keeper" }));
            Assert.That(albums.Single(x => x.Title == "Paper Moons").IsComplete(), Is.True);
            Assert.That(albums.Where(x => x.Title != "Paper Moons").All(x => !x.Monitored && !x.IsComplete()), Is.True);
        }
    }
}
