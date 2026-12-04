using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>
    /// When a user last played one of their Navidrome playlists. Subsonic doesn't record playlist plays,
    /// and Home's "Recently played" shows playlists alongside albums.
    /// </summary>
    [Index(nameof(UserId), nameof(PlaylistId), IsUnique = true)]
    public class PlaylistPlay
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(User))]
        public int UserId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual User User { get; set; } = null!;

        [Required]
        public required string PlaylistId { get; set; }

        [Required]
        public DateTime PlayedAt { get; set; }
    }
}
