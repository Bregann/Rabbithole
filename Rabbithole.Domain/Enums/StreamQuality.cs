namespace Rabbithole.Domain.Enums
{
    /// <summary>Per-device stream quality. Anything but Original asks Navidrome to transcode to MP3</summary>
    public enum StreamQuality
    {
        Original,
        High,
        Medium,
        Low
    }
}
