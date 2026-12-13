using Hangfire;
using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Requests.Requests;
using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Requests;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.YouTube;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Requests
{
    /// <summary>
    /// Pasting a YouTube link on the Requests page queues it for <see cref="YouTubeDownloadService"/> straight away: reading a
    /// link with yt-dlp takes a while, so the job does that rather than the request. YouTube downloads don't count towards
    /// the weekly request limit, which is there for Lidarr's searches.
    /// </summary>
    public class YouTubeRequestService(
        AppDbContext context,
        IYtDlpClient ytDlpClient,
        IBackgroundJobClient backgroundJobClient,
        ICurrentUserHelper currentUserHelper,
        TimeProvider timeProvider) : IYouTubeRequestService
    {
        /// <summary>The most of a playlist one download saves</summary>
        public const int MaxPlaylistItems = 100;

        private const int MaxDownloadsListed = 50;
        private const string NotSetUp = "YouTube downloads aren't set up";
        private const string NotYouTube = "That isn't a YouTube link";

        public async Task<Result<DownloadYouTubeDto>> Download(DownloadYouTubeRequest request)
        {
            var url = request.Url.Trim();

            if (!ytDlpClient.IsConfigured)
            {
                return Result.Fail<DownloadYouTubeDto>(NotSetUp);
            }

            if (!url.IsYouTubeUrl())
            {
                return Result.Fail<DownloadYouTubeDto>(NotYouTube);
            }

            if (await context.YouTubeDownloads.AnyAsync(x => x.Url == url && (x.Status == YouTubeDownloadStatus.Queued || x.Status == YouTubeDownloadStatus.Downloading)))
            {
                return Result.ConflictFail<DownloadYouTubeDto>("That's already downloading");
            }

            // Until the job has read the link, its title is the link and its item count 0 (see YouTubeDownloadService)
            var download = new YouTubeDownload
            {
                UserId = currentUserHelper.UserId,
                Url = url,
                Title = url.Truncate(512),
                ItemCount = 0,
                Status = YouTubeDownloadStatus.Queued,
                RequestedAt = timeProvider.GetUtcNow().UtcDateTime
            };

            await context.YouTubeDownloads.AddAsync(download);
            await context.SaveChangesAsync();

            backgroundJobClient.Enqueue<IYouTubeDownloadService>(x => x.RunDownload(download.Id));
            Log.Information($"[YouTube] User {download.UserId} queued {url}");

            return Result.Ok(new DownloadYouTubeDto { Id = download.Id });
        }

        public async Task<GetYouTubeDownloadsDto> GetDownloads()
        {
            if (!ytDlpClient.IsConfigured)
            {
                return new GetYouTubeDownloadsDto { Enabled = false };
            }

            var userId = currentUserHelper.UserId;

            return new GetYouTubeDownloadsDto
            {
                Enabled = true,
                Downloads = await context.YouTubeDownloads
                    .Where(x => x.UserId == userId)
                    .OrderByDescending(x => x.RequestedAt)
                    .ThenByDescending(x => x.Id)
                    .Take(MaxDownloadsListed)
                    .Select(x => new YouTubeDownloadItem
                    {
                        Id = x.Id,
                        Url = x.Url,
                        Title = x.Title,
                        Channel = x.Channel,
                        ThumbnailUrl = x.ThumbnailUrl,
                        ItemCount = x.ItemCount,
                        Status = x.Status,
                        Progress = x.Progress,
                        Message = x.Message,
                        RequestedAt = x.RequestedAt,
                        FinishedAt = x.FinishedAt
                    })
                    .ToArrayAsync()
            };
        }
    }
}
