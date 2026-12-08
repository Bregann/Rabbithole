namespace Rabbithole.Domain.DTOs.Requests.Requests
{
    public class RequestAlbumRequest
    {
        /// <summary>The album's MusicBrainz release group id, from a request search</summary>
        public required string ForeignAlbumId { get; set; }

        /// <summary>True to let Lidarr search and download by itself; false to choose a release from the interactive search</summary>
        public bool SearchAutomatically { get; set; } = true;
    }
}
