using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>
    /// An artist or album someone asked Lidarr to fetch. Lidarr holds the download itself; this row records who asked
    /// and when (for the weekly limit) and which Lidarr album or artist to read the status from.
    /// </summary>
    [Index(nameof(UserId), nameof(RequestedAt))]
    [Index(nameof(ForeignAlbumId))]
    [Index(nameof(ForeignArtistId))]
    public class MusicRequest
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(User))]
        public int UserId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual User User { get; set; } = null!;

        [Required]
        public RequestKind Kind { get; set; }

        [Required]
        [MaxLength(512)]
        public required string ArtistName { get; set; }

        /// <summary>Null for an artist request</summary>
        [MaxLength(512)]
        public string? AlbumTitle { get; set; }

        /// <summary>The artist's MusicBrainz id, which Lidarr knows it by</summary>
        [Required]
        [MaxLength(64)]
        public required string ForeignArtistId { get; set; }

        /// <summary>The album's MusicBrainz release group id. Null for an artist request</summary>
        [MaxLength(64)]
        public string? ForeignAlbumId { get; set; }

        [Required]
        public int LidarrArtistId { get; set; }

        /// <summary>Null for an artist request</summary>
        public int? LidarrAlbumId { get; set; }

        /// <summary>The cover (or artist picture) Lidarr's lookup gave, so the request list doesn't need to look it up again</summary>
        [MaxLength(2048)]
        public string? CoverUrl { get; set; }

        [Required]
        public DateTime RequestedAt { get; set; }
    }
}
