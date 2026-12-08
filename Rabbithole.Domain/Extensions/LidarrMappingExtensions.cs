using Rabbithole.Domain.DTOs.Lidarr;
using System.Text.Json;

namespace Rabbithole.Domain.Extensions
{
    /// <summary>
    /// Reads Lidarr's resources the way Rabbithole needs them. Pictures always come from their remote address: Lidarr's own
    /// copies (/MediaCover/...) need its API key, which never leaves the server.
    /// </summary>
    public static class LidarrMappingExtensions
    {
        public static string? GetCoverUrl(this LidarrAlbum album)
        {
            return NonEmpty(album.RemoteCover) ?? RemoteImage(album.Images, "cover");
        }

        public static string? GetPictureUrl(this LidarrArtist artist)
        {
            return NonEmpty(artist.RemotePoster) ?? RemoteImage(artist.Images, "poster") ?? RemoteImage(artist.Images, "fanart");
        }

        /// <summary>The wide backdrop picture, for the top of an artist's page</summary>
        public static string? GetFanartUrl(this LidarrArtist artist)
        {
            return RemoteImage(artist.Images, "fanart") ?? RemoteImage(artist.Images, "banner");
        }

        /// <summary>Tracks on the edition Lidarr monitors: its statistics once added, otherwise the monitored release's own count</summary>
        public static int? GetExpectedTrackCount(this LidarrAlbum album)
        {
            if (album.Statistics?.TrackCount is > 0)
            {
                return album.Statistics.TrackCount;
            }

            var releases = album.Releases ?? [];
            var release = releases.FirstOrDefault(x => x.ValueKind == JsonValueKind.Object && x.TryGetProperty("monitored", out var monitored) && monitored.ValueKind == JsonValueKind.True);

            return release.ValueKind == JsonValueKind.Object && release.TryGetProperty("trackCount", out var count) && count.TryGetInt32(out var tracks) && tracks > 0
                ? tracks
                : null;
        }

        /// <summary>Whether Lidarr has a file for every track on the monitored edition</summary>
        public static bool IsComplete(this LidarrAlbum album)
        {
            return album.Statistics is { TrackCount: > 0 } statistics && statistics.TrackFileCount >= statistics.TrackCount;
        }

        private static string? RemoteImage(LidarrImage[] images, string coverType)
        {
            var image = images.FirstOrDefault(x => string.Equals(x.CoverType, coverType, StringComparison.OrdinalIgnoreCase));
            return NonEmpty(image?.RemoteUrl) ?? (image?.Url?.StartsWith("http", StringComparison.OrdinalIgnoreCase) == true ? image.Url : null);
        }

        private static string? NonEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
