using System.Text.Json.Serialization;

namespace Rabbithole.Domain.DTOs.ListenBrainz
{
    /// <summary>GET /1/user/{name}/listens</summary>
    public class ListenBrainzListensEnvelope
    {
        public ListenBrainzListensPayload? Payload { get; set; }
    }

    public class ListenBrainzListensPayload
    {
        public ListenBrainzListen[] Listens { get; set; } = [];
    }

    public class ListenBrainzListen
    {
        /// <summary>Unix seconds</summary>
        public long ListenedAt { get; set; }

        public ListenBrainzListenMetadata? TrackMetadata { get; set; }
    }

    public class ListenBrainzListenMetadata
    {
        public string? ArtistName { get; set; }
        public string? TrackName { get; set; }
        public string? ReleaseName { get; set; }
        public ListenBrainzAdditionalInfo? AdditionalInfo { get; set; }
        public ListenBrainzMbidMapping? MbidMapping { get; set; }
    }

    /// <summary>Whatever the submitting client sent. Some send numbers as strings, so those are read either way</summary>
    public class ListenBrainzAdditionalInfo
    {
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public double? DurationMs { get; set; }

        /// <summary>Seconds</summary>
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public double? Duration { get; set; }

        public string? RecordingMbid { get; set; }
    }

    /// <summary>What ListenBrainz matched the listen to in MusicBrainz</summary>
    public class ListenBrainzMbidMapping
    {
        public string? RecordingMbid { get; set; }
    }
}
