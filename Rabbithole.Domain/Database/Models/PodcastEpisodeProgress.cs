using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>Where a user got to in an episode, so it resumes there on any device</summary>
    [Index(nameof(UserId), nameof(PodcastEpisodeId), IsUnique = true)]
    [Index(nameof(UserId), nameof(UpdatedAt))]
    public class PodcastEpisodeProgress
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(User))]
        public int UserId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual User User { get; set; } = null!;

        [Required]
        [ForeignKey(nameof(PodcastEpisode))]
        public int PodcastEpisodeId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual PodcastEpisode PodcastEpisode { get; set; } = null!;

        [Required]
        public int PositionSeconds { get; set; }

        [Required]
        public bool IsPlayed { get; set; }

        [Required]
        public DateTime UpdatedAt { get; set; }
    }
}
