using Hangfire;
using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Requests;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.YouTube;
using Serilog;

namespace Rabbithole.Domain.Services.Requests
{
    /// <summary>
    /// Runs a queued YouTube download with yt-dlp: reads what the link is (title, channel, cover and how many of a
    /// playlist to save), then saves it, updating its progress every couple of seconds so the Requests page can show it.
    /// Navidrome then scans for the new files, and the download is only done once that has finished, so the app knows when to
    /// load Recently added again.
    /// </summary>
    public class YouTubeDownloadService(
        AppDbContext context,
        IYtDlpClient ytDlpClient,
        ILibraryScanHelper libraryScanHelper,
        TimeProvider timeProvider) : IYouTubeDownloadService
    {
        public static readonly TimeSpan ProgressInterval = TimeSpan.FromSeconds(2);

        private const int MaxMessageLength = 1000;
        private const string NothingThere = "Couldn't find anything to download at that link";
        private const string NotScanned = "It'll be in your library after Navidrome's next scan";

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

            // The files were already saved when the server stopped: only the scan is left
            if (download.FinishedAt is { } savedAt)
            {
                await AddToLibrary(download, download.Message, savedAt);
                return;
            }

            await Update(downloadId, YouTubeDownloadStatus.Downloading, 0, null, null);

            double latest = 0;
            double saved = 0;
            var title = download.Title;
            var itemCount = download.ItemCount;

            try
            {
                // Before reading the link, which takes a while, so a folder that can't be written to says so at once
                ytDlpClient.CheckDownloadFolder();

                // A queued download hasn't been read yet (an item count of 0), unless this is Hangfire running it again
                if (itemCount == 0)
                {
                    var info = await ytDlpClient.GetInfo(download.Url);

                    if (info == null || info.IsEmptyPlaylist())
                    {
                        await Update(downloadId, YouTubeDownloadStatus.Failed, null, NothingThere, timeProvider.GetUtcNow().UtcDateTime);
                        Log.Warning($"[YouTube] Nothing to download at {download.Url}");
                        return;
                    }

                    title = info.DisplayTitle().Truncate(512) ?? download.Url;
                    itemCount = info.ItemCount(YouTubeRequestService.MaxPlaylistItems);
                    var channel = info.DisplayChannel().Truncate(512);
                    var thumbnailUrl = info.ThumbnailUrl() is { Length: <= 2048 } thumbnail ? thumbnail : null;

                    await context.YouTubeDownloads
                        .Where(x => x.Id == downloadId)
                        .ExecuteUpdateAsync(x => x
                            .SetProperty(d => d.Title, title)
                            .SetProperty(d => d.Channel, channel)
                            .SetProperty(d => d.ThumbnailUrl, thumbnailUrl)
                            .SetProperty(d => d.ItemCount, itemCount));
                }

                Log.Information($"[YouTube] Downloading {title} ({itemCount} item(s)) for user {download.UserId}");
                var task = ytDlpClient.Download(download.Url, itemCount, progress => Interlocked.Exchange(ref latest, progress));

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
                    Log.Warning($"[YouTube] {title} failed: {result.Error}");
                    return;
                }

                var message = result.SavedCount < itemCount
                    ? $"Saved {result.SavedCount} of {itemCount}{(result.Error != null ? $". {result.Error}" : "")}"
                    : null;

                await Update(downloadId, YouTubeDownloadStatus.Downloading, 1, message, finishedAt);
                Log.Information($"[YouTube] Saved {result.SavedCount} file(s) from {title}");
                await AddToLibrary(download, message, finishedAt);
            }
            catch (ExternalServiceException ex)
            {
                await Update(downloadId, YouTubeDownloadStatus.Failed, null, ex.Message, timeProvider.GetUtcNow().UtcDateTime);
                Log.Error(ex, $"[YouTube] {title} failed");
            }
            catch (Exception ex)
            {
                await Update(downloadId, YouTubeDownloadStatus.Failed, null, "Something went wrong saving it", timeProvider.GetUtcNow().UtcDateTime);
                Log.Error(ex, $"[YouTube] {title} failed");
            }
        }

        /// <summary>The files are saved whatever happens here, so a scan that doesn't work never fails the download</summary>
        private async Task AddToLibrary(YouTubeDownload download, string? message, DateTime finishedAt)
        {
            var scanned = false;

            try
            {
                scanned = await libraryScanHelper.ScanForNewFiles(download.UserId);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, $"[YouTube] Navidrome couldn't scan for download {download.Id}");
            }

            var note = scanned ? message : string.Join(". ", new[] { message?.TrimEnd('.'), NotScanned }.OfType<string>());
            await Update(download.Id, YouTubeDownloadStatus.Done, 1, note, finishedAt);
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
            var trimmed = message.Truncate(MaxMessageLength);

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
