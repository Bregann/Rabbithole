namespace Rabbithole.Domain.Interfaces.Api.Audiobooks
{
    public interface IAudiobookUploadCleanupService
    {
        /// <summary>Hangfire job: clears away uploads nobody has added to for a day</summary>
        Task CleanUpAbandonedUploads();
    }
}
