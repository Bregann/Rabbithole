using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.Extensions
{
    /// <summary>What each quality asks Navidrome for. Shared by the app's stream and the cast stream</summary>
    public static class StreamQualityExtensions
    {
        /// <summary>The max bit rate in kbps; 0 means "no limit", so Original gets the file as it is</summary>
        public static int ToMaxBitRate(this StreamQuality quality) => quality switch
        {
            StreamQuality.High => 320,
            StreamQuality.Medium => 192,
            StreamQuality.Low => 128,
            _ => 0
        };

        /// <summary>The format to transcode to; null means "don't transcode"</summary>
        public static string? ToTranscodeFormat(this StreamQuality quality) => quality == StreamQuality.Original ? null : "mp3";
    }
}
