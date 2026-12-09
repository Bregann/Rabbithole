using Rabbithole.Domain.DTOs.Audiobooks.Requests;
using Rabbithole.Domain.DTOs.Audiobooks.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Audiobooks
{
    public interface IAudiobookUploadService
    {
        Task<Result<StartAudiobookUploadDto>> StartUpload(StartAudiobookUploadRequest request);
        Task<Result<UploadAudiobookChunkDto>> UploadChunk(UploadAudiobookChunkRequest request, Stream chunk);
        Task<Result<GetAudiobookUploadDto>> GetUpload(Guid uploadId);
        Task<Result> CancelUpload(CancelAudiobookUploadRequest request);
    }
}
