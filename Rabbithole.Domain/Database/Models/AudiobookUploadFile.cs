using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>One file of an upload: an audio file, or the book's cover</summary>
    [Index(nameof(AudiobookUploadId), nameof(Index), IsUnique = true)]
    public class AudiobookUploadFile
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(AudiobookUpload))]
        public Guid AudiobookUploadId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual AudiobookUpload AudiobookUpload { get; set; } = null!;

        /// <summary>The file's place in the upload, which also names it while it's staged</summary>
        [Required]
        public int Index { get; set; }

        /// <summary>The name it was uploaded with, made safe to save</summary>
        [Required]
        [MaxLength(255)]
        public required string FileName { get; set; }

        [Required]
        public long SizeBytes { get; set; }

        [Required]
        public long ReceivedBytes { get; set; }

        [Required]
        public bool IsCover { get; set; }
    }
}
