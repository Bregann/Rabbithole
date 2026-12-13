using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>A book found in the audiobooks folder: one folder of audio files, read by the scan job</summary>
    [Index(nameof(FolderPath), IsUnique = true)]
    public class Audiobook
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>The book's folder, relative to the AudiobooksPath setting, with forward slashes</summary>
        [Required]
        [MaxLength(1000)]
        public required string FolderPath { get; set; }

        [Required]
        [MaxLength(500)]
        public required string Title { get; set; }

        [MaxLength(500)]
        public string? Author { get; set; }

        [MaxLength(500)]
        public string? Narrator { get; set; }

        public string? Description { get; set; }

        public int? Year { get; set; }

        [Required]
        public int DurationSeconds { get; set; }

        /// <summary>The files' names, sizes and change times hashed, so a scan only rereads a book whose files changed</summary>
        [Required]
        [MaxLength(64)]
        public required string Signature { get; set; }

        [Required]
        public DateTime AddedAt { get; set; }

        [Required]
        public DateTime ScannedAt { get; set; }

        public virtual ICollection<AudiobookFile> Files { get; set; } = [];

        public virtual ICollection<AudiobookChapter> Chapters { get; set; } = [];
    }
}
