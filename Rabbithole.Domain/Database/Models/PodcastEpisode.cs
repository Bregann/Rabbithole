using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>One item from a podcast's feed. Kept when it drops out of the feed, so progress on it isn't lost</summary>
    [Index(nameof(PodcastFeedId), nameof(Guid), IsUnique = true)]
    [Index(nameof(PodcastFeedId), nameof(PublishedAt))]
    public class PodcastEpisode
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(PodcastFeed))]
        public int PodcastFeedId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual PodcastFeed PodcastFeed { get; set; } = null!;

        /// <summary>The feed's guid for the item, or its audio URL when it has none. Matches items between refreshes</summary>
        [Required]
        [MaxLength(2048)]
        public required string Guid { get; set; }

        [Required]
        [MaxLength(1000)]
        public required string Title { get; set; }

        /// <summary>Plain text, HTML stripped</summary>
        public string? Description { get; set; }

        [Required]
        public DateTime PublishedAt { get; set; }

        /// <summary>From the feed, which doesn't always say: 0 when unknown</summary>
        [Required]
        public int DurationSeconds { get; set; }

        [Required]
        [MaxLength(2048)]
        public required string AudioUrl { get; set; }

        [MaxLength(100)]
        public string? ContentType { get; set; }

        /// <summary>The feed's itunes:season, when it numbers its seasons</summary>
        public int? SeasonNumber { get; set; }

        /// <summary>The feed's itunes:episode, when it numbers its episodes</summary>
        public int? EpisodeNumber { get; set; }
    }
}
