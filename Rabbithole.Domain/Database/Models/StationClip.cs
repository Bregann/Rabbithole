using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>
    /// One thing the station host says, shared by everyone. Lines are pooled by what they're about (a station, an artist,
    /// a time of day, a kind of silly bit) and reused once a pool is full, so each line is written and spoken only once.
    /// A clip is planned when a station is tuned in, then written and spoken in the background (or when it's first played)
    /// </summary>
    [Index(nameof(Segment), nameof(Subject), nameof(VoiceId))]
    public class StationClip
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public StationSegment Segment { get; set; }

        /// <summary>What the pool is keyed by: "genre:rock", an artist's normalised name, "morning", "weather"</summary>
        [Required]
        [MaxLength(300)]
        public required string Subject { get; set; }

        /// <summary>The subject as the host says it: "Rock Radio", "AC/DC", "morning"</summary>
        [Required]
        [MaxLength(300)]
        public required string SubjectName { get; set; }

        /// <summary>The ElevenLabs voice it's spoken in: a new voice starts new pools rather than mixing voices</summary>
        [Required]
        [MaxLength(100)]
        public required string VoiceId { get; set; }

        /// <summary>The line, once written</summary>
        [MaxLength(1000)]
        public string? Text { get; set; }

        [Required]
        public StationClipStatus Status { get; set; }

        /// <summary>An estimate from the text until it's spoken, then the audio's length</summary>
        [Required]
        public int DurationSeconds { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        /// <summary>When the status last changed, so a clip stuck generating (the API restarted mid-way) can be picked up again</summary>
        [Required]
        public DateTime StatusChangedAt { get; set; }
    }
}
