using Rabbithole.Domain.DTOs.Requests.Requests;
using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Requests
{
    public interface IYouTubeRequestService
    {
        /// <summary>Queues a link to be saved as audio in the YouTube folder; the download job reads what it is</summary>
        Task<Result<DownloadYouTubeDto>> Download(DownloadYouTubeRequest request);

        Task<GetYouTubeDownloadsDto> GetDownloads();
    }
}
