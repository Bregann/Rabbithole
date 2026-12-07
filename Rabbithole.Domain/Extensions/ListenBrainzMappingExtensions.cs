using Rabbithole.Domain.DTOs.Discover;
using Rabbithole.Domain.DTOs.Discover.Responses;
using Rabbithole.Domain.DTOs.ListenBrainz;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Rabbithole.Domain.Extensions
{
    /// <summary>Turns ListenBrainz's JSPF playlists into the items the API returns</summary>
    public static partial class ListenBrainzMappingExtensions
    {
        private const string RecordingUrlPrefix = "https://musicbrainz.org/recording/";

        /// <summary>The playlist's id, the last part of its identifier URL</summary>
        public static string GetId(this ListenBrainzPlaylist playlist)
        {
            return playlist.Identifier.TrimEnd('/').Split('/')[^1];
        }

        /// <summary>The generator that made it, or the playlist's id when it wasn't generated (so it never groups with another)</summary>
        public static string GetKind(this ListenBrainzPlaylist playlist)
        {
            return playlist.Extension?.Playlist?.AdditionalMetadata?.AlgorithmMetadata?.SourcePatch ?? playlist.GetId();
        }

        public static string? GetCreatedFor(this ListenBrainzPlaylist playlist)
        {
            return playlist.Extension?.Playlist?.CreatedFor;
        }

        /// <summary>"Weekly Exploration for rob, week of 2026-08-24 Mon" becomes "Weekly Exploration"</summary>
        public static string GetShortName(this ListenBrainzPlaylist playlist)
        {
            var createdFor = playlist.GetCreatedFor();

            if (string.IsNullOrEmpty(createdFor))
            {
                return playlist.Title;
            }

            var suffix = playlist.Title.IndexOf($" for {createdFor}", StringComparison.OrdinalIgnoreCase);
            return suffix > 0 ? playlist.Title[..suffix] : playlist.Title;
        }

        /// <summary>The annotation as plain text: the weekly playlists' is HTML</summary>
        public static string? GetDescription(this ListenBrainzPlaylist playlist)
        {
            if (string.IsNullOrWhiteSpace(playlist.Annotation))
            {
                return null;
            }

            var text = WebUtility.HtmlDecode(HtmlTag().Replace(playlist.Annotation, " "));
            return Whitespace().Replace(text, " ").Trim();
        }

        public static MadeForYouPlaylistItem ToMadeForYouPlaylistItem(this ListenBrainzPlaylist playlist) => new()
        {
            Id = playlist.GetId(),
            Name = playlist.GetShortName(),
            Kind = playlist.GetKind(),
            Description = playlist.GetDescription(),
            CreatedAt = playlist.Date?.ToUniversalTime() ?? DateTime.MinValue
        };

        public static SongMatchQuery ToSongMatchQuery(this ListenBrainzTrack track)
        {
            var credits = track.Extension?.Track?.AdditionalMetadata?.Artists
                .Select(x => x.ArtistCreditName)
                .OfType<string>()
                .ToArray();

            return new SongMatchQuery
            {
                Title = track.Title,
                ArtistCredit = track.Creator,
                ArtistNames = credits is { Length: > 0 } ? credits : track.Creator.SplitArtistCredit(),
                RecordingMbid = track.GetRecordingMbid()
            };
        }

        /// <summary>The release's cover, small enough for a list row. Null when ListenBrainz doesn't know one</summary>
        public static string? GetCoverUrl(this ListenBrainzTrack track)
        {
            var metadata = track.Extension?.Track?.AdditionalMetadata;

            return metadata?.CaaId != null && !string.IsNullOrEmpty(metadata.CaaReleaseMbid)
                ? $"https://coverartarchive.org/release/{metadata.CaaReleaseMbid}/{metadata.CaaId}-250.jpg"
                : null;
        }

        /// <summary>The recording's MusicBrainz id, from the identifier URL (a string, or an array of them)</summary>
        public static string? GetRecordingMbid(this ListenBrainzTrack track)
        {
            if (track.Identifier is not { } identifier)
            {
                return null;
            }

            IEnumerable<string?> urls = identifier.ValueKind switch
            {
                JsonValueKind.String => [identifier.GetString()],
                JsonValueKind.Array => identifier.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()),
                _ => []
            };

            return urls
                .OfType<string>()
                .Where(x => x.StartsWith(RecordingUrlPrefix, StringComparison.OrdinalIgnoreCase))
                .Select(x => x[RecordingUrlPrefix.Length..].TrimEnd('/'))
                .FirstOrDefault();
        }

        [GeneratedRegex("<[^>]+>")]
        private static partial Regex HtmlTag();

        [GeneratedRegex(@"\s+")]
        private static partial Regex Whitespace();
    }
}
