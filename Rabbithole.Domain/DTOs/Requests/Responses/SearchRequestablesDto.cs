using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Requests.Responses
{
    /// <summary>Artists and albums MusicBrainz knows (through Lidarr), marked when the library or a request already has them</summary>
    public class SearchRequestablesDto
    {
        public RequestableArtistItem[] Artists { get; set; } = [];
        public RequestableAlbumItem[] Albums { get; set; } = [];
    }

    public class RequestableArtistItem
    {
        public required string ForeignArtistId { get; set; }
        public required string Name { get; set; }

        /// <summary>MusicBrainz's note telling artists with the same name apart</summary>
        public string? Disambiguation { get; set; }

        public string? ArtistType { get; set; }
        public string? ImageUrl { get; set; }
        public string[] Genres { get; set; } = [];

        /// <summary>The same artist in the library, when there is one</summary>
        public ArtistSummaryItem? LibraryArtist { get; set; }

        /// <summary>The household's request for this artist, when there is one</summary>
        public int? RequestId { get; set; }
    }

    public class RequestableAlbumItem
    {
        public required string ForeignAlbumId { get; set; }
        public required string Title { get; set; }
        public required string ArtistName { get; set; }
        public required string ForeignArtistId { get; set; }
        public int? Year { get; set; }

        /// <summary>Album, EP, Single, ...</summary>
        public string? AlbumType { get; set; }

        public string? CoverUrl { get; set; }

        /// <summary>The library's copy of the album, when there is one</summary>
        public string? LibraryAlbumId { get; set; }

        /// <summary>The household's request for this album, when there is one</summary>
        public int? RequestId { get; set; }
    }
}
