namespace Rabbithole.Domain.DTOs.Shared
{
    public class SongItem
    {
        public required string Id { get; set; }
        public required string Title { get; set; }
        public required string ArtistName { get; set; }
        public string? ArtistId { get; set; }
        public required string AlbumName { get; set; }
        public string? AlbumId { get; set; }
        public string? CoverArtId { get; set; }

        /// <summary>The original file's MIME type, e.g. audio/flac. Speakers need it to play a cast song at Original quality</summary>
        public string? ContentType { get; set; }

        public required int DurationSeconds { get; set; }
        public int? TrackNumber { get; set; }
        public required bool IsFavourite { get; set; }
        public required int PlayCount { get; set; }
    }
}
