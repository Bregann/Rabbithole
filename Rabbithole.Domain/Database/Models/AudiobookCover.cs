using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>A book's cover, shrunk to one of the sizes the app shows when the book is scanned</summary>
    [Index(nameof(AudiobookId), nameof(Size), IsUnique = true)]
    public class AudiobookCover
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(Audiobook))]
        public int AudiobookId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual Audiobook Audiobook { get; set; } = null!;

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
