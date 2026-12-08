namespace Rabbithole.Domain.DTOs.Requests.Responses
{
    public class RequestAlbumDto
    {
        /// <summary>The new request, so the app can open its interactive search</summary>
        public required int RequestId { get; set; }
    }
}
