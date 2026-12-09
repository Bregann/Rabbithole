using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>A user following a podcast. Only feeds someone follows are refreshed</summary>
    [Index(nameof(UserId), nameof(PodcastFeedId), IsUnique = true)]
    public class PodcastSubscription
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(User))]
        public int UserId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual User User { get; set; } = null!;

        [Required]
        [ForeignKey(nameof(PodcastFeed))]
        public int PodcastFeedId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual PodcastFeed PodcastFeed { get; set; } = null!;

        [Required]
        public DateTime SubscribedAt { get; set; }
    }
}
