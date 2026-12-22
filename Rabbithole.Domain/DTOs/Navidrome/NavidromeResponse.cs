using System.Text.Json.Serialization;

namespace Rabbithole.Domain.DTOs.Navidrome
{
    /// <summary>Every Subsonic JSON reply is wrapped in "subsonic-response"</summary>
    public class NavidromeEnvelope
    {
        [JsonPropertyName("subsonic-response")]
        public NavidromeResponse? Response { get; set; }
    }

    /// <summary>
    /// One Subsonic reply. Only the payload for the endpoint that was called is filled in. Subsonic reports failures
    /// as HTTP 200 with status "failed" and an error code.
    /// </summary>
    public class NavidromeResponse
    {
        public string Status { get; set; } = "";
        public NavidromeError? Error { get; set; }

        public NavidromeAlbum? Album { get; set; }
        public NavidromeAlbumList? AlbumList2 { get; set; }
        public NavidromeArtistIndexes? Artists { get; set; }
        public NavidromeArtist? Artist { get; set; }
        public NavidromePlaylistList? Playlists { get; set; }
        public NavidromePlaylist? Playlist { get; set; }
        public NavidromeSearchResult? SearchResult3 { get; set; }
        public NavidromeSearchResult? Starred2 { get; set; }
        public NavidromeSongList? RandomSongs { get; set; }
        public NavidromeSong? Song { get; set; }
        public NavidromeLyricsList? LyricsList { get; set; }
        public NavidromeSongList? SimilarSongs2 { get; set; }
        public NavidromeScanStatus? ScanStatus { get; set; }
        public NavidromePlayQueue? PlayQueue { get; set; }
        public NavidromeGenreList? Genres { get; set; }
        public NavidromeSongList? SongsByGenre { get; set; }

        public bool IsOk => Status == "ok";
    }

    public class NavidromeError
    {
        public int Code { get; set; }
        public string Message { get; set; } = "";
    }

    /// <summary>Subsonic error codes Rabbithole acts on</summary>
    public static class NavidromeErrorCodes
    {
        public const int WrongCredentials = 40;
        public const int NotAllowed = 50;
        public const int NotFound = 70;
    }
}
