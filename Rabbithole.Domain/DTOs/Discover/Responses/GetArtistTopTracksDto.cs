namespace Rabbithole.Domain.DTOs.Discover.Responses
{
    public class GetArtistTopTracksDto
    {
        public TopTrackItem[] Tracks { get; set; } = [];
    }

    public class TopTrackItem
    {
        public required long DeezerId { get; set; }
        public required string Title { get; set; }
        public string? AlbumTitle { get; set; }
        public required int DurationSeconds { get; set; }
        public string? CoverUrl { get; set; }

        /// <summary>Whether Deezer has a 30-second preview to play</summary>
        public required bool HasPreview { get; set; }
    }
}
