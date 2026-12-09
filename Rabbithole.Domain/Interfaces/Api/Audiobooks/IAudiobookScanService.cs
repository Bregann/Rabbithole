namespace Rabbithole.Domain.Interfaces.Api.Audiobooks
{
    public interface IAudiobookScanService
    {
        /// <summary>Brings the books in step with the audiobooks folder. Run by Hangfire</summary>
        Task ScanLibrary();
    }
}
