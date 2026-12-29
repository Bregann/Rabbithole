using System.ComponentModel.DataAnnotations;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>
    /// How loud a song is, so players can level the volume between songs. From the file's own ReplayGain tag, or measured
    /// once from the audio when it has none. Shared by everyone, as Navidrome's song ids are
    /// </summary>
    public class SongLoudness
    {
        [Key]
        [MaxLength(255)]
        public required string SongId { get; set; }

        /// <summary>Average loudness in LUFS (about -7 for a loud modern song, -20 for a quiet one). Null when it couldn't be measured</summary>
        public double? LoudnessLufs { get; set; }

        /// <summary>The file's size when it was checked: a different size means the file was replaced, so it's checked again</summary>
        public long? FileSizeBytes { get; set; }

        [Required]
        public DateTime CheckedAt { get; set; }
    }
}
