namespace Rabbithole.Domain.DTOs.Player.Requests
{
    public class GetSongLevelsRequest
    {
        public string[] SongIds { get; set; } = [];

        /// <summary>
        /// Measure the ones that aren't known yet straight away, for songs about to play. Off for a whole library of
        /// downloads: the hourly job gets to those
        /// </summary>
        public bool MeasureMissing { get; set; }
    }
}
