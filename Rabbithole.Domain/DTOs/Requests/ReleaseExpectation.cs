namespace Rabbithole.Domain.DTOs.Requests
{
    /// <summary>What Lidarr knows about the album, to judge each release against</summary>
    public class ReleaseExpectation
    {
        /// <summary>Tracks on the edition Lidarr monitors; null when it doesn't know</summary>
        public int? TrackCount { get; init; }

        /// <summary>The edition's length; null when Lidarr doesn't know</summary>
        public int? DurationSeconds { get; init; }
    }
}
