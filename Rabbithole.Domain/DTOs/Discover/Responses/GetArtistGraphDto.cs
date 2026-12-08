using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Discover.Responses
{
    /// <summary>An artist and the artists around them on Deezer, two steps out, each marked when the library has them</summary>
    public class GetArtistGraphDto
    {
        public required GraphArtistItem Centre { get; set; }

        /// <summary>Everyone else: ring 1 is related to the centre, ring 2 to someone in ring 1</summary>
        public GraphArtistItem[] Artists { get; set; } = [];

        public GraphLinkItem[] Links { get; set; } = [];
    }

    public class GraphArtistItem
    {
        public required long DeezerId { get; set; }
        public required string Name { get; set; }
        public string? PictureUrl { get; set; }
        public required int FanCount { get; set; }

        /// <summary>0 for the centre, 1 for related artists, 2 for theirs</summary>
        public required int Ring { get; set; }

        /// <summary>The same artist in the library, when there is one</summary>
        public ArtistSummaryItem? LibraryArtist { get; set; }
    }

    public class GraphLinkItem
    {
        public required long FromId { get; set; }
        public required long ToId { get; set; }
    }
}
