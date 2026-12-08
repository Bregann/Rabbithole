using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>
    /// A song or artist a user marked "Not for me": radio, shuffle and Discover leave it out. It stays in the library and
    /// can still be played on purpose.
    /// </summary>
    [Index(nameof(UserId), nameof(Kind), nameof(NavidromeId), IsUnique = true)]
    public class BlockedItem
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(User))]
        public int UserId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual User User { get; set; } = null!;

        [Required]
        public BlockedItemKind Kind { get; set; }

        /// <summary>The song's or artist's Navidrome id</summary>
        [Required]
        [MaxLength(200)]
        public required string NavidromeId { get; set; }

        /// <summary>The song's title or the artist's name, for the list in Settings</summary>
        [Required]
        [MaxLength(500)]
        public required string Name { get; set; }

        /// <summary>A song's artist, for the list in Settings</summary>
        [MaxLength(500)]
        public string? ArtistName { get; set; }

        /// <summary>
        /// The normalised artist name (artists) or artist and title (songs), so copies on other albums and names from
        /// ListenBrainz match too
        /// </summary>
        [Required]
        [MaxLength(1000)]
        public required string MatchKey { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }
    }
}
