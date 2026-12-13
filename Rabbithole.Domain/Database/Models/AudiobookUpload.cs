using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>
    /// A book someone is uploading. Its files are written to a hidden staging folder in the audiobooks folder, then moved
    /// into Author/Title once they've all arrived and been checked. Kept afterwards as a record of who added the book
    /// </summary>
    [Index(nameof(UserId), nameof(CompletedAt))]
    [Index(nameof(CompletedAt), nameof(UpdatedAt))]
    public class AudiobookUpload
    {
        /// <summary>A random id, since it names the staging folder and goes in every chunk's address</summary>
        [Key]
        public Guid Id { get; set; }

        [Required]
        [ForeignKey(nameof(User))]
        public int UserId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual User User { get; set; } = null!;

        [Required]
        [MaxLength(200)]
        public required string Title { get; set; }

        [Required]
        [MaxLength(200)]
        public required string Author { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        /// <summary>When the last chunk arrived: uploads left alone for a day are cleared away</summary>
        [Required]
        public DateTime UpdatedAt { get; set; }

        /// <summary>Null until the book has been moved into the library</summary>
        public DateTime? CompletedAt { get; set; }

        /// <summary>Where the book went, relative to the audiobooks folder, once completed</summary>
        [MaxLength(1000)]
        public string? FolderPath { get; set; }

        public virtual ICollection<AudiobookUploadFile> Files { get; set; } = [];
    }
}
