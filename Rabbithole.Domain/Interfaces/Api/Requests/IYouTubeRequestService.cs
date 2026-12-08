using Rabbithole.Domain.DTOs.Requests.Requests;
using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Requests
{
    public interface IYouTubeRequestService
    {
        /// <summary>What a pasted link is (title, channel, how many videos), before downloading it</summary>
        Task<Result<GetYouTubeInfoDto>> GetInfo(string url);

        /// <summary>Queues a link to be saved as audio in the YouTube folder</summary>
        Task<Result<DownloadYouTubeDto>> Download(DownloadYouTubeRequest request);

        Task<GetYouTubeDownloadsDto> GetDownloads();
    }
}
