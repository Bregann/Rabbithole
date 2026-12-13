namespace Rabbithole.Domain.DTOs.Requests.Requests
{
    public class MonitorArtistRequest
    {
        /// <summary>The artist's MusicBrainz id</summary>
        public required string ForeignArtistId { get; set; }
    }
}
