using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>Where a user got to in a book (a file and a position in it), so it resumes there on any device</summary>
    [Index(nameof(UserId), nameof(AudiobookId), IsUnique = true)]
    [Index(nameof(UserId), nameof(UpdatedAt))]
    public class AudiobookProgress
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(User))]
        public int UserId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual User User { get; set; } = null!;

        [Required]
        [ForeignKey(nameof(Audiobook))]
        public int AudiobookId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual Audiobook Audiobook { get; set; } = null!;

        /// <summary>The file's place in the book, which survives a rescan (its id may not)</summary>
        [Required]
        public int FileIndex { get; set; }

        /// <summary>Within that file</summary>
        [Required]
        public int PositionSeconds { get; set; }

        [Required]
        public bool IsFinished { get; set; }

        [Required]
        public DateTime UpdatedAt { get; set; }
    }
}
