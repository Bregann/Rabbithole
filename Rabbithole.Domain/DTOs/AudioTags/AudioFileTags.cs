namespace Rabbithole.Domain.DTOs.AudioTags
{
    /// <summary>What an audio file's tags say, as read by ATL.NET. Every field is optional: plenty of files have few tags</summary>
    public class AudioFileTags
    {
        public string? Title { get; set; }
        public string? Album { get; set; }
        public string? Artist { get; set; }
        public string? AlbumArtist { get; set; }

        /// <summary>Audiobook rips put the narrator here</summary>
        public string? Composer { get; set; }

        public string? Description { get; set; }
        public int? Year { get; set; }
        public double DurationSeconds { get; set; }
        public AudioFileChapter[] Chapters { get; set; } = [];

        /// <summary>The embedded cover, the front cover if there's more than one</summary>
        public byte[]? Picture { get; set; }
    }

    public class AudioFileChapter
    {
        public string? Title { get; set; }
        public double StartSeconds { get; set; }
    }
}
