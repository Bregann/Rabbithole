namespace Rabbithole.Domain.DTOs.Requests.Requests
{
    public class RequestArtistRequest
    {
        /// <summary>The artist's MusicBrainz id, from a request search</summary>
        public required string ForeignArtistId { get; set; }
    }
}
