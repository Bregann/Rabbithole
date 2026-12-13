using Rabbithole.Domain.DTOs.Audiobooks.Requests;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Audiobooks
{
    public interface IAudiobookProgressService
    {
        Task<Result> SaveProgress(SaveAudiobookProgressRequest request);
        Task<Result> SetFinished(SetAudiobookFinishedRequest request);
    }
}
