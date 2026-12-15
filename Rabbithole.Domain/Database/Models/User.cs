using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rabbithole.Domain.Database.Models
{
    /// <summary>
    /// A Navidrome account that has signed in to Rabbithole. Navidrome stays the source of truth for the
    /// library, playlists and stars; this row only holds what Rabbithole needs to act as that user.
    /// </summary>
    public class User
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>The Navidrome username, stored lowercased and trimmed</summary>
        [Required]
        public required string Username { get; set; }

        /// <summary>
        /// The Navidrome password, encrypted with ASP.NET Data Protection. It has to be reversible because
        /// Subsonic token auth needs md5(password + salt) on every call.
        /// </summary>
        [Required]
        public required string EncryptedPassword { get; set; }

        /// <summary>The first user to sign in becomes the admin</summary>
        [Required]
        public bool IsAdmin { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        [Required]
        public DateTime LastLoginAt { get; set; }

        /// <summary>The user's ListenBrainz account, for the Discover page. Null until they link one in Settings</summary>
        [MaxLength(64)]
        public string? ListenBrainzUsername { get; set; }

        /// <summary>
        /// When the user's listens from before Rabbithole were last copied from ListenBrainz, for the yearly wrap-up.
        /// Null while that's still to do: a newly linked account is imported by a background job
        /// </summary>
        public DateTime? ListenBrainzImportedAt { get; set; }

        /// <summary>Radio leaves out live recordings ("Song (Live)", albums "Live at ..."), set in Settings</summary>
        [Required]
        public bool RadioSkipsLiveSongs { get; set; }
    }
}
