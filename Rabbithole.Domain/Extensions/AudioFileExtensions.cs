namespace Rabbithole.Domain.Extensions
{
    /// <summary>Which files in the audiobooks folder are audio, and what to tell the browser they are</summary>
    public static class AudioFileExtensions
    {
        private static readonly Dictionary<string, string> _contentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            [".mp3"] = "audio/mpeg",
            [".m4b"] = "audio/mp4",
            [".m4a"] = "audio/mp4",
            [".mp4"] = "audio/mp4",
            [".aac"] = "audio/aac",
            [".ogg"] = "audio/ogg",
            [".oga"] = "audio/ogg",
            [".opus"] = "audio/ogg",
            [".flac"] = "audio/flac",
            [".wav"] = "audio/wav"
        };

        private static readonly string[] _coverNames = ["cover", "folder", "front", "poster"];
        private static readonly string[] _imageExtensions = [".jpg", ".jpeg", ".png", ".webp"];

        public static bool IsAudioFile(this string path) => _contentTypes.ContainsKey(Path.GetExtension(path));

        public static string ToAudioContentType(this string path) =>
            _contentTypes.TryGetValue(Path.GetExtension(path), out var contentType) ? contentType : "application/octet-stream";

        public static bool IsImageFile(this string path) => _imageExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

        /// <summary>cover.jpg, folder.png and the like: the names players look for first</summary>
        public static bool IsCoverImageName(this string path) =>
            path.IsImageFile() && _coverNames.Contains(Path.GetFileNameWithoutExtension(path), StringComparer.OrdinalIgnoreCase);
    }
}
