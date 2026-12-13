namespace Rabbithole.Domain.DTOs.Deezer
{
    /// <summary>A track from /artist/{id}/top or /track/{id}</summary>
    public class DeezerTrack
    {
        public long Id { get; set; }
        public string Title { get; set; } = "";

        /// <summary>Seconds</summary>
        public int Duration { get; set; }

        /// <summary>A signed 30-second MP3 that expires, so it's fetched again for every play</summary>
        public string? Preview { get; set; }

        public int Rank { get; set; }
        public DeezerTrackArtist? Artist { get; set; }
        public DeezerTrackAlbum? Album { get; set; }
        public DeezerError? Error { get; set; }
    }

    public class DeezerTrackArtist
    {
        public long Id { get; set; }
        public string Name { get; set; } = "";
    }

    public class DeezerTrackAlbum
    {
        public long Id { get; set; }
        public string Title { get; set; } = "";
        public string? CoverMedium { get; set; }
    }
}
