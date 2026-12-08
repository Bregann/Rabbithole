using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>
    /// A podcast's artwork, shrunk to one of the sizes the app shows. Podcast artwork is often 3000px and several MB, far
    /// too big for a list of covers, so it's resized once when the feed is fetched instead of on every request
    /// </summary>
    [Index(nameof(PodcastFeedId), nameof(Size), IsUnique = true)]
    public class PodcastFeedImage
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(PodcastFeed))]
        public int PodcastFeedId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual PodcastFeed PodcastFeed { get; set; } = null!;

        /// <summary>The width and height in pixels</summary>
        [Required]
        public int Size { get; set; }

        [Required]
        public required byte[] Data { get; set; }

        [Required]
        [MaxLength(100)]
        public required string ContentType { get; set; }
    }
}
