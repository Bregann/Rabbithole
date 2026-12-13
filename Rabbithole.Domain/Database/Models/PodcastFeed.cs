using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>
    /// A podcast's RSS feed. Navidrome has no podcasts, so Rabbithole fetches feeds itself. One row per feed, shared by
    /// everyone subscribed to it
    /// </summary>
    [Index(nameof(FeedUrl), IsUnique = true)]
    public class PodcastFeed
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(2048)]
        public required string FeedUrl { get; set; }

        [Required]
        [MaxLength(500)]
        public required string Title { get; set; }

        [MaxLength(500)]
        public string? Author { get; set; }

        /// <summary>Plain text, HTML stripped</summary>
        public string? Description { get; set; }

        [MaxLength(2048)]
        public string? WebsiteUrl { get; set; }

        /// <summary>Where the artwork came from; the resized copies are in PodcastFeedImages</summary>
        [MaxLength(2048)]
        public string? ImageUrl { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        [Required]
        public DateTime LastRefreshedAt { get; set; }

        public virtual ICollection<PodcastEpisode> Episodes { get; set; } = [];
    }
}
