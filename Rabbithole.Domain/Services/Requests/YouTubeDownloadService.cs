using Hangfire;
using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Api.Requests;
using Rabbithole.Domain.Interfaces.Helpers.YouTube;
using Serilog;

namespace Rabbithole.Domain.Services.Requests
{
    /// <summary>
    /// Runs a queued YouTube download with yt-dlp, saving its progress every couple of seconds so the Requests page can
    /// show it. Navidrome finds the new files on its next scan.
    /// </summary>
    public class YouTubeDownloadService(AppDbContext context, IYtDlpClient ytDlpClient, TimeProvider timeProvider) : IYouTubeDownloadService
    {
        public static readonly TimeSpan ProgressInterval = TimeSpan.FromSeconds(2);

        private const int MaxMessageLength = 1000;

        /// <summary>A failed download isn't retried: the error is shown and the user can paste the link again</summary>
        [AutomaticRetry(Attempts = 0)]
        public async Task RunDownload(int downloadId)
        {
            var download = await context.YouTubeDownloads.AsNoTracking().FirstOrDefaultAsync(x => x.Id == downloadId);

            // Hangfire runs a job again if the server stopped part way, so a finished one is left alone
            if (download == null || download.Status is YouTubeDownloadStatus.Done or YouTubeDownloadStatus.Failed)
            {
                return;
            }

            await Update(downloadId, YouTubeDownloadStatus.Downloading, 0, null, null);
            Log.Information($"[YouTube] Downloading {download.Title} for user {download.UserId}");

            double latest = 0;
            double saved = 0;

            try
            {
                var task = ytDlpClient.Download(download.Url, download.ItemCount, progress => Interlocked.Exchange(ref latest, progress));

                while (await Task.WhenAny(task, Task.Delay(ProgressInterval)) != task)
                {
                    var progress = Math.Round(Volatile.Read(ref latest), 3);

                    if (progress > saved)
                    {
                        saved = progress;
                        await Update(downloadId, YouTubeDownloadStatus.Downloading, progress, null, null);
                    }
                }

                var result = await task;
                var finishedAt = timeProvider.GetUtcNow().UtcDateTime;

                if (result.SavedCount == 0)
                {
                    await Update(downloadId, YouTubeDownloadStatus.Failed, null, result.Error ?? "Nothing was saved", finishedAt);
                    Log.Warning($"[YouTube] {download.Title} failed: {result.Error}");
                    return;
                }

                var message = result.SavedCount < download.ItemCount
                    ? $"Saved {result.SavedCount} of {download.ItemCount}{(result.Error != null ? $". {result.Error}" : "")}"
                    : null;

                await Update(downloadId, YouTubeDownloadStatus.Done, 1, message, finishedAt);
                Log.Information($"[YouTube] Saved {result.SavedCount} file(s) from {download.Title}");
            }
            catch (ExternalServiceException ex)
            {
                await Update(downloadId, YouTubeDownloadStatus.Failed, null, ex.Message, timeProvider.GetUtcNow().UtcDateTime);
                Log.Error(ex, $"[YouTube] {download.Title} failed");
            }
            catch (Exception ex)
            {
                await Update(downloadId, YouTubeDownloadStatus.Failed, null, "Something went wrong saving it", timeProvider.GetUtcNow().UtcDateTime);
                Log.Error(ex, $"[YouTube] {download.Title} failed");
            }
        }

        public async Task UpdateYtDlp()
        {
            if (ytDlpClient.IsConfigured)
            {
                await ytDlpClient.Update();
            }
        }

        private async Task Update(int downloadId, YouTubeDownloadStatus status, double? progress, string? message, DateTime? finishedAt)
        {
            var trimmed = message is { Length: > MaxMessageLength } ? message[..MaxMessageLength] : message;

            await context.YouTubeDownloads
                .Where(x => x.Id == downloadId)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(d => d.Status, status)
                    .SetProperty(d => d.Progress, progress)
                    .SetProperty(d => d.Message, trimmed)
                    .SetProperty(d => d.FinishedAt, finishedAt));
        }
    }
}
