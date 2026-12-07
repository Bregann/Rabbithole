namespace Rabbithole.Domain.DTOs.AudioMuse
{
    /// <summary>One song from AudioMuse's /api/similar_tracks. ItemId is the Navidrome song id</summary>
    public class AudioMuseSimilarTrack
    {
        public string ItemId { get; set; } = "";
        public string? Title { get; set; }
        public string? Author { get; set; }
        public string? Album { get; set; }

        /// <summary>How far the song is from the one asked about; smaller sounds more alike</summary>
        public double Distance { get; set; }
    }
}
