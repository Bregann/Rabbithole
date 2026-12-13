using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>One audio file of a book, in play order. Each is one item in the player's queue</summary>
    [Index(nameof(AudiobookId), nameof(Index), IsUnique = true)]
    public class AudiobookFile
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(Audiobook))]
        public int AudiobookId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual Audiobook Audiobook { get; set; } = null!;

        /// <summary>Its place in the book, from 0</summary>
        [Required]
        public int Index { get; set; }

        /// <summary>Relative to the AudiobooksPath setting, with forward slashes</summary>
        [Required]
        [MaxLength(1000)]
        public required string RelativePath { get; set; }

        /// <summary>What the queue calls it: the book's title for a single-file book, else the file's title or name</summary>
        [Required]
        [MaxLength(500)]
        public required string Title { get; set; }

        [Required]
        public int DurationSeconds { get; set; }

        [Required]
        [MaxLength(100)]
        public required string ContentType { get; set; }

        [Required]
        public long SizeBytes { get; set; }
    }
}
