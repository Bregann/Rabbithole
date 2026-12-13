using Rabbithole.Domain.DTOs.Audiobooks.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Audiobooks
{
    public interface IAudiobookBrowseService
    {
        Task<GetAudiobooksDto> GetAudiobooks();
        Task<Result<GetAudiobookDto>> GetAudiobook(int audiobookId);

        /// <summary>Starts a scan of the audiobooks folder in the background</summary>
        Result RequestScan();
    }
}
