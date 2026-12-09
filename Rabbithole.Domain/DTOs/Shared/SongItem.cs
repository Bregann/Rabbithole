using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Shared
{
    /// <summary>Anything the player can queue: a Navidrome song, a podcast episode or a part of an audiobook (see MediaIdExtensions)</summary>
    public class SongItem
    {
        public MediaKind Kind { get; set; } = MediaKind.Song;
        public required string Id { get; set; }
        public required string Title { get; set; }
        public required string ArtistName { get; set; }
        public string? ArtistId { get; set; }
        public required string AlbumName { get; set; }
        public string? AlbumId { get; set; }

        /// <summary>Set for an episode: the podcast its name links to, in place of an artist or album</summary>
        public int? PodcastId { get; set; }

        /// <summary>Set for a part of an audiobook: the book its name links to</summary>
        public int? AudiobookId { get; set; }

        public string? CoverArtId { get; set; }

        /// <summary>The original file's MIME type, e.g. audio/flac. Speakers need it to play a cast song at Original quality</summary>
        public string? ContentType { get; set; }

        public required int DurationSeconds { get; set; }
        public int? TrackNumber { get; set; }
        public required bool IsFavourite { get; set; }
        public required int PlayCount { get; set; }
    }
}
