namespace Rabbithole.Domain.DTOs.Requests.Responses
{
    /// <summary>What to request for a song the library doesn't have: Lidarr only downloads whole albums, so its album</summary>
    public class SearchSongAlbumDto
    {
        /// <summary>The song's album, as given or as Deezer has it; null when neither knows</summary>
        public required string? AlbumTitle { get; set; }

        /// <summary>The search the results come from, for the app's search box</summary>
        public required string Query { get; set; }

        /// <summary>The song's album first, when MusicBrainz has it</summary>
        public required SearchRequestablesDto Results { get; set; }
    }
}
