using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using System.Text.Json;
using static Rabbithole.Domain.MockLidarr.MockCatalogue;

namespace Rabbithole.Domain.MockLidarr
{
    /// <summary>
    /// DEBUG-only stand-in for Lidarr, used when the LidarrUrl setting is empty. It already has the mock library's albums;
    /// anything else from the mock catalogue can be added. Its interactive search returns a mix of Soulseek, torrent and
    /// usenet releases with varied sizes, track counts and rejections. A grabbed release "downloads" for 40 seconds and is
    /// then imported, except Paper Satellites' Velvet Static, whose downloads always fail.
    /// </summary>
    public class MockLidarrClient : ILidarrClient
    {
        private const int DownloadSeconds = 40;
        private const int AutomaticSearchSeconds = 5;
        private const int TrackSeconds = 230;
        private const string FailingAlbum = "Velvet Static";
        private const string RootFolder = "/music";

        private readonly TimeProvider _timeProvider;
        private readonly Lock _lock = new();
        private readonly List<LidarrArtist> _artists = [];
        private readonly List<MockAlbumState> _albums = [];
        private readonly Dictionary<string, (int AlbumId, LidarrRelease Release, DateTime CachedAt)> _releaseCache = [];

        /// <summary>An album Lidarr has, and its pretend download</summary>
        private sealed class MockAlbumState
        {
            public required LidarrAlbum Album { get; init; }
            public bool Imported { get; set; }
            public DateTime? GrabbedAt { get; set; }
            public string? GrabbedTitle { get; set; }
            public long GrabbedSize { get; set; }
        }

        public MockLidarrClient(TimeProvider timeProvider)
        {
            _timeProvider = timeProvider;

            // Lidarr manages the library already, so its albums are imported
            foreach (var artist in Artists.Where(x => x.Albums.Any(album => album.InLibrary)))
            {
                var added = AddArtistLocked(ToLookupArtist(artist));
                added.Monitored = true;

                foreach (var album in artist.Albums.Where(x => x.InLibrary))
                {
                    _albums.Add(new MockAlbumState { Album = ToLidarrAlbum(artist, album, added, monitored: true), Imported = true });
                }
            }
        }

        public bool IsConfigured => true;

        /// <summary>There's no Lidarr web page to open</summary>
        public string? GetArtistPageUrl(string foreignArtistId) => null;

        public Task<LidarrArtist[]> LookupArtists(string term)
        {
            var matches = ForeignIdTerm(term) is { } id
                ? Artists.Where(x => ArtistId(x) == id)
                : Artists.Where(x => Matches(term, x.Name));

            return Task.FromResult<LidarrArtist[]>([.. matches.Take(10).Select(ToLookupArtist)]);
        }

        public Task<LidarrAlbum[]> LookupAlbums(string term)
        {
            var albums = Artists.SelectMany(artist => artist.Albums.Select(album => (Artist: artist, Album: album)));
            var matches = ForeignIdTerm(term) is { } id
                ? albums.Where(x => AlbumId(x.Artist, x.Album) == id)
                : albums.Where(x => Matches(term, $"{x.Artist.Name} {x.Album.Title}"));

            return Task.FromResult<LidarrAlbum[]>([.. matches.Take(20).Select(x => ToLidarrAlbum(x.Artist, x.Album, ToLookupArtist(x.Artist), monitored: false))]);
        }

        public Task<LidarrArtist?> GetArtist(int artistId)
        {
            lock (_lock)
            {
                return Task.FromResult(_artists.FirstOrDefault(x => x.Id == artistId) is { } artist ? WithStatistics(artist) : null);
            }
        }

        public Task<LidarrArtist?> GetArtistByForeignId(string foreignArtistId)
        {
            lock (_lock)
            {
                return Task.FromResult(_artists.FirstOrDefault(x => x.ForeignArtistId == foreignArtistId) is { } artist ? WithStatistics(artist) : null);
            }
        }

        public Task<LidarrAlbum?> GetAlbumByForeignId(string foreignAlbumId)
        {
            lock (_lock)
            {
                return Task.FromResult(_albums.FirstOrDefault(x => x.Album.ForeignAlbumId == foreignAlbumId) is { } state ? Snapshot(state) : null);
            }
        }

        public Task<LidarrAlbum[]> GetAlbums(int[] albumIds)
        {
            lock (_lock)
            {
                return Task.FromResult<LidarrAlbum[]>([.. _albums.Where(x => albumIds.Contains(x.Album.Id)).Select(Snapshot)]);
            }
        }

        public Task<LidarrAlbum[]> GetArtistAlbums(int artistId)
        {
            lock (_lock)
            {
                var artist = _artists.FirstOrDefault(x => x.Id == artistId);

                if (artist == null)
                {
                    return Task.FromResult<LidarrAlbum[]>([]);
                }

                // Lidarr knows all of an artist's albums once it has the artist, monitoring only the ones asked for
                var catalogue = Artists.First(x => ArtistId(x) == artist.ForeignArtistId);

                foreach (var album in catalogue.Albums.Where(album => !_albums.Any(x => x.Album.ForeignAlbumId == AlbumId(catalogue, album))))
                {
                    AddAlbumLocked(catalogue, album, artist).Album.Monitored = false;
                }

                return Task.FromResult<LidarrAlbum[]>([.. _albums.Where(x => x.Album.ArtistId == artistId).Select(Snapshot)]);
            }
        }

        public Task<LidarrArtist> AddArtist(LidarrArtist artist)
        {
            lock (_lock)
            {
                var added = AddArtistLocked(artist);

                // "all": monitor and search for everything they've made
                if (artist.AddOptions?.Monitor == "all")
                {
                    var catalogue = Artists.First(x => ArtistId(x) == artist.ForeignArtistId);

                    foreach (var album in catalogue.Albums.Where(album => !_albums.Any(x => x.Album.ForeignAlbumId == AlbumId(catalogue, album))))
                    {
                        StartAutomaticSearch(AddAlbumLocked(catalogue, album, added));
                    }
                }

                // "latest": monitor and search for their newest album
                if (artist.AddOptions?.Monitor == "latest")
                {
                    var catalogue = Artists.First(x => ArtistId(x) == artist.ForeignArtistId);
                    var latest = catalogue.Albums.Where(x => x.AlbumType == "Album").OrderByDescending(x => x.Year).FirstOrDefault() ?? catalogue.Albums[0];
                    var state = AddAlbumLocked(catalogue, latest, added);
                    state.GrabbedAt = Now.AddSeconds(AutomaticSearchSeconds);
                    state.GrabbedTitle = $"{catalogue.Name} - {latest.Title} ({latest.Year}) [FLAC]";
                    state.GrabbedSize = EstimateSize(latest, 900);
                }

                return Task.FromResult(WithStatistics(added));
            }
        }

        public Task<LidarrAlbum> AddAlbum(LidarrAlbum album)
        {
            lock (_lock)
            {
                if (_albums.Any(x => x.Album.ForeignAlbumId == album.ForeignAlbumId))
                {
                    throw new InvalidOperationException("This album has already been added");
                }

                var (catalogueArtist, catalogueAlbum) = FindCatalogueAlbum(album.ForeignAlbumId);
                var artist = _artists.FirstOrDefault(x => x.ForeignArtistId == ArtistId(catalogueArtist)) ?? AddArtistLocked(album.Artist ?? ToLookupArtist(catalogueArtist));
                var state = AddAlbumLocked(catalogueArtist, catalogueAlbum, artist);

                if (album.AddOptions?.SearchForNewAlbum == true)
                {
                    StartAutomaticSearch(state);
                }

                return Task.FromResult(Snapshot(state));
            }
        }

        public Task SetAlbumsMonitored(int[] albumIds, bool monitored)
        {
            lock (_lock)
            {
                foreach (var state in _albums.Where(x => albumIds.Contains(x.Album.Id)))
                {
                    state.Album.Monitored = monitored;
                }
            }

            return Task.CompletedTask;
        }

        public Task SetArtistMonitored(int artistId, bool monitored, string? monitorNewItems)
        {
            lock (_lock)
            {
                if (_artists.FirstOrDefault(x => x.Id == artistId) is { } artist)
                {
                    artist.Monitored = monitored;
                    artist.MonitorNewItems = monitorNewItems ?? artist.MonitorNewItems;
                }
            }

            return Task.CompletedTask;
        }

        public Task SearchAlbums(int[] albumIds)
        {
            lock (_lock)
            {
                foreach (var state in _albums.Where(x => albumIds.Contains(x.Album.Id) && !x.Imported))
                {
                    StartAutomaticSearch(state);
                }
            }

            return Task.CompletedTask;
        }

        public async Task<LidarrRelease[]> GetReleases(int albumId)
        {
            // Lidarr waits for every indexer, so the real search takes a while
            await Task.Delay(TimeSpan.FromSeconds(1.5));

            lock (_lock)
            {
                var state = _albums.FirstOrDefault(x => x.Album.Id == albumId);

                if (state == null)
                {
                    return [];
                }

                var (artist, album) = FindCatalogueAlbum(state.Album.ForeignAlbumId);
                var releases = MockReleases.For(artist, album, TrackSeconds);

                foreach (var release in releases)
                {
                    _releaseCache[$"{release.IndexerId}_{release.Guid}"] = (albumId, release, Now);
                }

                return releases;
            }
        }

        public Task<bool> GrabRelease(string guid, int indexerId)
        {
            lock (_lock)
            {
                if (!_releaseCache.TryGetValue($"{indexerId}_{guid}", out var cached) || Now - cached.CachedAt > TimeSpan.FromMinutes(30))
                {
                    return Task.FromResult(false);
                }

                var state = _albums.First(x => x.Album.Id == cached.AlbumId);
                state.Imported = false;
                state.GrabbedAt = Now;
                state.GrabbedTitle = cached.Release.Title;
                state.GrabbedSize = cached.Release.Size;
                return Task.FromResult(true);
            }
        }

        public Task<LidarrQueueRecord[]> GetQueue()
        {
            lock (_lock)
            {
                Advance();

                return Task.FromResult<LidarrQueueRecord[]>([.. _albums
                    .Where(x => x.GrabbedAt is { } grabbed && grabbed <= Now && !x.Imported && Now - grabbed < TimeSpan.FromSeconds(DownloadSeconds))
                    .Select(x =>
                    {
                        var done = Math.Clamp((Now - x.GrabbedAt!.Value).TotalSeconds / DownloadSeconds, 0, 1);

                        return new LidarrQueueRecord
                        {
                            Id = x.Album.Id,
                            ArtistId = x.Album.ArtistId,
                            AlbumId = x.Album.Id,
                            Title = x.GrabbedTitle,
                            Size = x.GrabbedSize,
                            Sizeleft = (decimal)(x.GrabbedSize * (1 - done)),
                            Status = "downloading",
                            TrackedDownloadStatus = "ok",
                            TrackedDownloadState = "downloading",
                            Protocol = "SoulseekDownloadProtocol",
                            DownloadClient = "Slskd"
                        };
                    })]);
            }
        }

        public Task<LidarrHistoryRecord[]> GetAlbumHistory(int artistId, int albumId)
        {
            lock (_lock)
            {
                Advance();

                var state = _albums.FirstOrDefault(x => x.Album.Id == albumId && x.Album.ArtistId == artistId);

                if (state?.GrabbedAt is not { } grabbed || grabbed > Now)
                {
                    return Task.FromResult<LidarrHistoryRecord[]>([]);
                }

                var history = new List<LidarrHistoryRecord>
                {
                    new() { Id = albumId * 10, AlbumId = albumId, ArtistId = artistId, SourceTitle = state.GrabbedTitle, Date = grabbed, EventType = "grabbed" }
                };

                if (Now - grabbed >= TimeSpan.FromSeconds(DownloadSeconds))
                {
                    var failed = state.Album.Title == FailingAlbum;

                    history.Add(new LidarrHistoryRecord
                    {
                        Id = (albumId * 10) + 1,
                        AlbumId = albumId,
                        ArtistId = artistId,
                        SourceTitle = state.GrabbedTitle,
                        Date = grabbed.AddSeconds(DownloadSeconds),
                        EventType = failed ? "downloadFailed" : "downloadImported",
                        Data = failed ? new() { ["message"] = "The Soulseek peer went offline before the download finished" } : []
                    });
                }

                return Task.FromResult<LidarrHistoryRecord[]>([.. history.OrderByDescending(x => x.Date)]);
            }
        }

        public Task<LidarrRootFolder[]> GetRootFolders()
        {
            return Task.FromResult<LidarrRootFolder[]>([new LidarrRootFolder { Id = 1, Name = "Music", Path = RootFolder, DefaultQualityProfileId = 1, DefaultMetadataProfileId = 1 }]);
        }

        public Task<LidarrProfile[]> GetQualityProfiles()
        {
            return Task.FromResult<LidarrProfile[]>([new LidarrProfile { Id = 1, Name = "Lossless" }, new LidarrProfile { Id = 2, Name = "Any" }]);
        }

        public Task<LidarrProfile[]> GetMetadataProfiles()
        {
            return Task.FromResult<LidarrProfile[]>([new LidarrProfile { Id = 1, Name = "Standard" }]);
        }

        private DateTime Now => _timeProvider.GetUtcNow().UtcDateTime;

        /// <summary>Finished downloads become imported (or fail, for the failing album)</summary>
        private void Advance()
        {
            foreach (var state in _albums.Where(x => x.GrabbedAt is { } grabbed && Now - grabbed >= TimeSpan.FromSeconds(DownloadSeconds)))
            {
                state.Imported = state.Album.Title != FailingAlbum;
            }
        }

        private void StartAutomaticSearch(MockAlbumState state)
        {
            var (artist, album) = FindCatalogueAlbum(state.Album.ForeignAlbumId);
            state.GrabbedAt = Now.AddSeconds(AutomaticSearchSeconds);
            state.GrabbedTitle = MockReleases.For(artist, album, TrackSeconds)[0].Title;
            state.GrabbedSize = EstimateSize(album, 900);
        }

        private LidarrArtist AddArtistLocked(LidarrArtist artist)
        {
            var existing = _artists.FirstOrDefault(x => x.ForeignArtistId == artist.ForeignArtistId);

            if (existing != null)
            {
                return existing;
            }

            var added = new LidarrArtist
            {
                Id = _artists.Count + 1,
                ArtistName = artist.ArtistName,
                ForeignArtistId = artist.ForeignArtistId,
                Overview = artist.Overview,
                ArtistType = artist.ArtistType,
                RemotePoster = artist.RemotePoster,
                Path = $"{RootFolder}/{artist.ArtistName}",
                RootFolderPath = RootFolder,
                QualityProfileId = 1,
                MetadataProfileId = 1,
                Monitored = artist.Monitored,
                MonitorNewItems = artist.MonitorNewItems ?? "none",
                Genres = artist.Genres,
                Added = Now
            };

            _artists.Add(added);
            return added;
        }

        private MockAlbumState AddAlbumLocked(MockCatalogueArtist artist, MockCatalogueAlbum album, LidarrArtist lidarrArtist)
        {
            var state = new MockAlbumState { Album = ToLidarrAlbum(artist, album, lidarrArtist, monitored: true) };
            state.Album.Id = _albums.Count + 1;
            _albums.Add(state);
            return state;
        }

        private LidarrAlbum ToLidarrAlbum(MockCatalogueArtist artist, MockCatalogueAlbum album, LidarrArtist lidarrArtist, bool monitored)
        {
            return new LidarrAlbum
            {
                Id = monitored ? _albums.Count + 1 : 0,
                Title = album.Title,
                ArtistId = lidarrArtist.Id,
                ForeignAlbumId = AlbumId(artist, album),
                Monitored = monitored,
                Duration = album.TrackCount * TrackSeconds * 1000,
                AlbumType = album.AlbumType,
                ReleaseDate = new DateTime(album.Year, 3, 14, 0, 0, 0, DateTimeKind.Utc),
                Releases = [JsonSerializer.SerializeToElement(new { foreignReleaseId = AlbumId(artist, album) + "-r", trackCount = album.TrackCount, monitored = true })],
                RemoteCover = CoverDataUrl($"{artist.Name}:{album.Title}"),
                Artist = lidarrArtist
            };
        }

        private static LidarrArtist ToLookupArtist(MockCatalogueArtist artist) => new()
        {
            ArtistName = artist.Name,
            ForeignArtistId = ArtistId(artist),
            Overview = artist.Overview,
            ArtistType = artist.ArtistType,
            Genres = artist.Genres ?? [],
            RemotePoster = CoverDataUrl(artist.Name)
        };

        /// <summary>A copy with the file counts as they are now, so callers can't change the mock's state</summary>
        private LidarrAlbum Snapshot(MockAlbumState state)
        {
            Advance();
            var (_, album) = FindCatalogueAlbum(state.Album.ForeignAlbumId);
            var json = JsonSerializer.Serialize(state.Album);
            var copy = JsonSerializer.Deserialize<LidarrAlbum>(json)!;
            copy.Id = state.Album.Id;
            copy.ArtistId = state.Album.ArtistId;
            copy.Statistics = new LidarrAlbumStatistics { TrackCount = album.TrackCount, TotalTrackCount = album.TrackCount, TrackFileCount = state.Imported ? album.TrackCount : 0 };
            return copy;
        }

        private LidarrArtist WithStatistics(LidarrArtist artist)
        {
            Advance();
            var albums = _albums.Where(x => x.Album.ArtistId == artist.Id).ToArray();
            var files = albums.Where(x => x.Imported).Sum(x => FindCatalogueAlbum(x.Album.ForeignAlbumId).Album.TrackCount);
            var tracks = albums.Where(x => x.Album.Monitored).Sum(x => FindCatalogueAlbum(x.Album.ForeignAlbumId).Album.TrackCount);
            artist.Statistics = new LidarrArtistStatistics { AlbumCount = albums.Length, TrackFileCount = files, TrackCount = tracks };
            return artist;
        }

        private static (MockCatalogueArtist Artist, MockCatalogueAlbum Album) FindCatalogueAlbum(string foreignAlbumId)
        {
            return Artists.SelectMany(artist => artist.Albums.Select(album => (artist, album))).First(x => AlbumId(x.artist, x.album) == foreignAlbumId);
        }

        private static long EstimateSize(MockCatalogueAlbum album, int kbps) => (long)album.TrackCount * TrackSeconds * kbps * 1000 / 8;

        private static string? ForeignIdTerm(string term) => term.StartsWith("lidarr:", StringComparison.OrdinalIgnoreCase) ? term[7..] : null;

        /// <summary>Every word of the search appears in the text, compared the way names are across services</summary>
        private static bool Matches(string term, string text)
        {
            var haystack = text.NormaliseTitle();
            return term.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word => haystack.Contains(word.NormaliseTitle()));
        }
    }
}
