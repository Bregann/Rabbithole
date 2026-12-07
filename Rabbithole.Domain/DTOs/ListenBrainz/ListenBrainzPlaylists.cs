using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rabbithole.Domain.DTOs.ListenBrainz
{
    /// <summary>GET /1/user/{name}/playlists/createdfor. The playlists in it come without their tracks</summary>
    public class ListenBrainzPlaylistList
    {
        public ListenBrainzPlaylistEnvelope[] Playlists { get; set; } = [];
    }

    /// <summary>GET /1/playlist/{id}, and each entry of a playlist list</summary>
    public class ListenBrainzPlaylistEnvelope
    {
        public ListenBrainzPlaylist? Playlist { get; set; }
    }

    /// <summary>A JSPF playlist</summary>
    public class ListenBrainzPlaylist
    {
        public string Title { get; set; } = "";

        /// <summary>The description, as HTML for the weekly playlists and plain text for the daily ones</summary>
        public string? Annotation { get; set; }

        public DateTime? Date { get; set; }

        /// <summary>The playlist's page, https://listenbrainz.org/playlist/{id}</summary>
        public string Identifier { get; set; } = "";

        public ListenBrainzPlaylistExtensions? Extension { get; set; }
        public ListenBrainzTrack[] Track { get; set; } = [];
    }

    public class ListenBrainzPlaylistExtensions
    {
        [JsonPropertyName("https://musicbrainz.org/doc/jspf#playlist")]
        public ListenBrainzPlaylistExtension? Playlist { get; set; }
    }

    public class ListenBrainzPlaylistExtension
    {
        /// <summary>The ListenBrainz user a generated playlist was made for</summary>
        public string? CreatedFor { get; set; }

        public ListenBrainzPlaylistMetadata? AdditionalMetadata { get; set; }
    }

    public class ListenBrainzPlaylistMetadata
    {
        public ListenBrainzAlgorithmMetadata? AlgorithmMetadata { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }

    public class ListenBrainzAlgorithmMetadata
    {
        /// <summary>Which generator made the playlist: weekly-exploration, weekly-jams, daily-jams, top-discoveries-of-2025, ...</summary>
        public string? SourcePatch { get; set; }
    }

    /// <summary>A JSPF track</summary>
    public class ListenBrainzTrack
    {
        public string Title { get; set; } = "";

        /// <summary>The whole artist credit, e.g. "Air & Beth Hirsch"</summary>
        public string Creator { get; set; } = "";

        public string? Album { get; set; }

        /// <summary>Milliseconds</summary>
        public double? Duration { get; set; }

        /// <summary>The MusicBrainz recording URL: an array of them in ListenBrainz's playlists, a single string in plain JSPF</summary>
        public JsonElement? Identifier { get; set; }

        public ListenBrainzTrackExtensions? Extension { get; set; }
    }

    public class ListenBrainzTrackExtensions
    {
        [JsonPropertyName("https://musicbrainz.org/doc/jspf#track")]
        public ListenBrainzTrackExtension? Track { get; set; }
    }

    public class ListenBrainzTrackExtension
    {
        public ListenBrainzTrackMetadata? AdditionalMetadata { get; set; }
    }

    public class ListenBrainzTrackMetadata
    {
        public ListenBrainzArtistCredit[] Artists { get; set; } = [];

        /// <summary>The Cover Art Archive image and the release it belongs to</summary>
        public long? CaaId { get; set; }

        public string? CaaReleaseMbid { get; set; }
    }

    public class ListenBrainzArtistCredit
    {
        public string? ArtistCreditName { get; set; }
        public string? ArtistMbid { get; set; }
    }
}
