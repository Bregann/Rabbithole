using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>
    /// One song listened to, for the yearly wrap-up. Navidrome only keeps a play count and the last play per song, so the
    /// history is kept here. The song's details are copied in, so the history still reads right after the library changes.
    /// </summary>
    [Index(nameof(UserId), nameof(ListenedAt))]
    public class Listen
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        [Required]
        [ForeignKey(nameof(User))]
        public int UserId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual User User { get; set; } = null!;

        [Required]
        public DateTime ListenedAt { get; set; }

        [Required]
        public ListenSource Source { get; set; }

        [Required]
        [MaxLength(512)]
        public required string Title { get; set; }

        [Required]
        [MaxLength(512)]
        public required string ArtistName { get; set; }

        [MaxLength(512)]
        public string? AlbumName { get; set; }

        /// <summary>Null when the source didn't say (some ListenBrainz clients don't send it)</summary>
        public int? DurationSeconds { get; set; }

        /// <summary>The Navidrome ids, for listens played in Rabbithole. ListenBrainz listens are matched to the library when shown</summary>
        [MaxLength(64)]
        public string? SongId { get; set; }

        [MaxLength(64)]
        public string? AlbumId { get; set; }

        [MaxLength(64)]
        public string? ArtistId { get; set; }

        [MaxLength(36)]
        public string? RecordingMbid { get; set; }
    }
}
