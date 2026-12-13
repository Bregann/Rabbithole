using System.Text.RegularExpressions;

namespace Rabbithole.Domain.Extensions
{
    public static partial class FileNameExtensions
    {
        // Every character Windows or Linux won't take in a name, plus control characters
        [GeneratedRegex(@"[<>:""/\\|?*\x00-\x1F]")]
        private static partial Regex Unsafe();

        [GeneratedRegex(@"\s+")]
        private static partial Regex Spaces();

        /// <summary>
        /// A name safe for one file or folder on any system: unsafe characters become spaces, and the leading dots and @
        /// that hide a folder (and "..") are dropped. Null when nothing is left
        /// </summary>
        public static string? ToSafeFileName(this string? value, int maxLength = 120)
        {
            if (value == null)
            {
                return null;
            }

            var name = Spaces().Replace(Unsafe().Replace(value, " "), " ").TrimStart('.', '@', ' ').TrimEnd();

            if (name.Length > maxLength)
            {
                name = name[..maxLength].Trim();
            }

            // Windows drops trailing dots and spaces, so two names differing only by them would be the same folder
            name = name.TrimEnd('.', ' ');
            return name.Length == 0 ? null : name;
        }

        /// <summary>A safe file name that keeps its extension when the name has to be shortened</summary>
        public static string? ToSafeFileNameWithExtension(this string? value, int maxLength = 120)
        {
            var extension = Path.GetExtension(value ?? "").ToLowerInvariant();
            var name = Path.GetFileNameWithoutExtension(value ?? "").ToSafeFileName(maxLength - extension.Length);
            return name == null || extension.Length == 0 ? null : $"{name}{extension}";
        }
    }
}
