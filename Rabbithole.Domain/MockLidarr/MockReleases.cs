using Rabbithole.Domain.DTOs.Lidarr;
using static Rabbithole.Domain.MockLidarr.MockCatalogue;

namespace Rabbithole.Domain.MockLidarr
{
    /// <summary>
    /// The interactive search results the mock Lidarr gives for an album: Soulseek (as Tubifarry's slskd indexer reports
    /// them), torrent and usenet, with good and bad sizes, track counts that match and don't, no seeders and Lidarr
    /// rejections, so the scoring, the Soulseek ordering and the recommendation all have something to show.
    /// </summary>
    public static class MockReleases
    {
        private const string Soulseek = "SoulseekDownloadProtocol";
        private const string Torrent = "TorrentDownloadProtocol";
        private const string Usenet = "UsenetDownloadProtocol";

        public static LidarrRelease[] For(MockCatalogueArtist artist, MockCatalogueAlbum album, int trackSeconds)
        {
            var name = $"{artist.Name} - {album.Title} ({album.Year})";
            var tracks = album.TrackCount;
            var seconds = tracks * trackSeconds;
            var seed = AlbumId(artist, album);

            return
            [
                Release(seed, 1, "Slskd", Soulseek, "FLAC", Size(seconds, 905), $"{name} [FLAC 905kbps] [{tracks} tracks] [vinylhoarder] [4.20MB/s]", ageHours: 0),
                Release(seed, 2, "Lantern", Torrent, "FLAC 24bit", Size(seconds, 2830), $"{name} [FLAC 24-96 WEB]", ageHours: 410, seeders: 42, leechers: 3),
                Release(seed, 3, "Driftnet", Usenet, "FLAC", Size(seconds, 960), $"{name} [FLAC] [CD]", ageHours: 1290),
                Release(seed, 4, "Slskd", Soulseek, "MP3-320", Size(seconds - trackSeconds, 320), $"{name} [MP3 320kbps] [{tracks - 1} tracks] [quietlistener] [1.10MB/s]", ageHours: 0),
                Release(seed, 5, "Slskd", Soulseek, "FLAC", Size(seconds, 240), $"{name} [FLAC] [{tracks} tracks] [freshrips99] [0.40MB/s]", ageHours: 0),
                Release(seed, 6, "Driftnet", Usenet, "MP3-VBR-V0", Size(seconds, 245), $"{name} [MP3 V0]", ageHours: 2210),
                Release(seed, 7, "Lantern", Torrent, "MP3-320", Size(seconds, 320), $"{name} [MP3 320]", ageHours: 3020, seeders: 0, leechers: 1),
                Release(seed, 8, "Lantern", Torrent, "FLAC", Size(seconds * 3, 1010), $"{artist.Name} - Discography (2019-{album.Year}) [FLAC]", ageHours: 880, seeders: 17, leechers: 6,
                    discography: true, rejections: ["Size is bigger than the quality profile allows", "Discography"]),
                Release(seed, 9, "Lantern", Torrent, "FLAC", Size(seconds + (6 * trackSeconds), 980), $"{name} [Deluxe Edition] [FLAC] [{tracks + 6} tracks]", ageHours: 150, seeders: 9, leechers: 0,
                    rejections: ["Wrong album edition: Deluxe Edition"])
            ];
        }

        private static long Size(int seconds, int kbps) => (long)seconds * kbps * 1000 / 8;

        private static LidarrRelease Release(string seed, int number, string indexer, string protocol, string quality, long size, string title, double ageHours,
            int? seeders = null, int? leechers = null, bool discography = false, string[]? rejections = null)
        {
            return new LidarrRelease
            {
                Guid = $"{(protocol == Soulseek ? "slskd" : protocol == Torrent ? "lantern" : "driftnet")}-{seed[..8]}-{number}",
                IndexerId = indexer switch { "Slskd" => 3, "Lantern" => 1, _ => 2 },
                Indexer = indexer,
                Protocol = protocol,
                Quality = new LidarrQualityModel { Quality = new LidarrQuality { Name = quality } },
                Size = size,
                Title = title,
                AgeHours = ageHours,
                Age = (int)(ageHours / 24),
                Seeders = seeders,
                Leechers = leechers,
                Discography = discography,
                Rejected = rejections is { Length: > 0 },
                Approved = rejections is not { Length: > 0 },
                Rejections = rejections ?? [],
                DownloadAllowed = true
            };
        }
    }
}
