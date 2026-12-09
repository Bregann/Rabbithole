using Rabbithole.Domain.DTOs.Audiobooks.Requests;
using Rabbithole.Domain.DTOs.Audiobooks.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Audiobooks
{
    public interface IAudiobookUploadCompleteService
    {
        Task<Result<CompleteAudiobookUploadDto>> CompleteUpload(CompleteAudiobookUploadRequest request);
    }
}
