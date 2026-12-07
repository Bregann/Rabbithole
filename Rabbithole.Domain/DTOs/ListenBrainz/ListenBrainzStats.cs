namespace Rabbithole.Domain.DTOs.ListenBrainz
{
    /// <summary>GET /1/stats/user/{name}/artists</summary>
    public class ListenBrainzArtistStatsEnvelope
    {
        public ListenBrainzArtistStats? Payload { get; set; }
    }

    public class ListenBrainzArtistStats
    {
        public ListenBrainzArtistStat[] Artists { get; set; } = [];
    }

    public class ListenBrainzArtistStat
    {
        public string ArtistName { get; set; } = "";
        public string? ArtistMbid { get; set; }
        public int ListenCount { get; set; }
    }
}
