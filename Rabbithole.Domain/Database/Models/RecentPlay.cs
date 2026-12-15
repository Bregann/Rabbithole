using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>
    /// Something the user started playing in Rabbithole: an album, playlist, artist, radio or a song on its own, for
    /// Home's "Recently played". Navidrome only knows which albums had a song scrobbled, so a radio would show as a run of
    /// albums the user never chose. Its name and cover are copied in when it's played, so Home needn't ask Navidrome for each
    /// </summary>
    [Index(nameof(UserId), nameof(Kind), nameof(ItemId), IsUnique = true)]
    [Index(nameof(UserId), nameof(PlayedAt))]
    public class RecentPlay
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(User))]
        public int UserId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual User User { get; set; } = null!;

        [Required]
        public RecentlyPlayedKind Kind { get; set; }

        /// <summary>The Navidrome id; for a radio, its seed ("song:{id}")</summary>
        [Required]
        [MaxLength(128)]
        public required string ItemId { get; set; }

        [Required]
        [MaxLength(512)]
        public required string Name { get; set; }

        /// <summary>The artist for an album or a song; what it is otherwise ("Playlist", "Radio", "Artist")</summary>
        [Required]
        [MaxLength(512)]
        public required string Subtitle { get; set; }

        /// <summary>The year for an album, the song count for a playlist</summary>
        [MaxLength(32)]
        public string? Meta { get; set; }

        [MaxLength(128)]
        public string? CoverArtId { get; set; }

        [Required]
        public DateTime PlayedAt { get; set; }
    }
}
