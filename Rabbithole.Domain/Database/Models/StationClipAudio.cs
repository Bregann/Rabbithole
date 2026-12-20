using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>A host clip's audio, kept apart from the clip so choosing clips never reads it. A clip is a few seconds of MP3</summary>
    public class StationClipAudio
    {
        [Key]
        [ForeignKey(nameof(StationClip))]
        public int StationClipId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual StationClip StationClip { get; set; } = null!;

        [Required]
        public required byte[] Data { get; set; }

        [Required]
        [MaxLength(100)]
        public required string ContentType { get; set; }
    }
}
