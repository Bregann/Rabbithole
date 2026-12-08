namespace Rabbithole.Domain.DTOs.Podcasts
{
    /// <summary>A podcast's artwork as downloaded, before it's resized. Internal only</summary>
    public class RemoteImage
    {
        public required byte[] Data { get; init; }
        public required string ContentType { get; init; }
    }
}
