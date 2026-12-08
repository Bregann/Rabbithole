using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>
    /// A chapter: from the file's chapter marks (an .m4b usually has them), or the whole file when a book is one file per
    /// chapter. Its start is within its file
    /// </summary>
    [Index(nameof(AudiobookId), nameof(Index), IsUnique = true)]
    public class AudiobookChapter
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(Audiobook))]
        public int AudiobookId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual Audiobook Audiobook { get; set; } = null!;

        [Required]
        public int Index { get; set; }

        [Required]
        [MaxLength(500)]
        public required string Title { get; set; }

        /// <summary>The file it's in, by the file's place in the book (file ids change when a book is rescanned)</summary>
        [Required]
        public int FileIndex { get; set; }

        [Required]
        public double StartSeconds { get; set; }

        [Required]
        public double DurationSeconds { get; set; }
    }
}
