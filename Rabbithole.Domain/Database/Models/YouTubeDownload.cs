using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>
    /// A YouTube video or playlist someone asked Rabbithole to save as audio. yt-dlp downloads it into the
    /// YouTubeDownloadPath folder, then has Navidrome scan so it's in the library.
    /// </summary>
    [Index(nameof(UserId), nameof(RequestedAt))]
    [Index(nameof(Status))]
    public class YouTubeDownload
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(User))]
        public int UserId { get; set; }

        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual User User { get; set; } = null!;

        [Required]
        [MaxLength(2048)]
        public required string Url { get; set; }

        [Required]
        [MaxLength(512)]
        public required string Title { get; set; }

        /// <summary>The channel, or the artist for YouTube Music</summary>
        [MaxLength(512)]
        public string? Channel { get; set; }

        [MaxLength(2048)]
        public string? ThumbnailUrl { get; set; }

        /// <summary>
        /// 1 for a video; how many of a playlist's videos will be saved. 0 until the download job has read the link (the title
        /// is the link until then)
        /// </summary>
        [Required]
        public int ItemCount { get; set; }

        [Required]
        public YouTubeDownloadStatus Status { get; set; }

        /// <summary>0 to 1 while downloading</summary>
        public double? Progress { get; set; }

        /// <summary>Why it failed, or which of a playlist's videos couldn't be saved</summary>
        [MaxLength(1000)]
        public string? Message { get; set; }

        [Required]
        public DateTime RequestedAt { get; set; }

        /// <summary>When its files were saved, or it failed. Set while still Downloading, it's waiting for Navidrome's scan</summary>
        public DateTime? FinishedAt { get; set; }
    }
}
