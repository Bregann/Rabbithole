using Hangfire;
using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Requests.Requests;
using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.DTOs.YouTube;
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
    /// Pasting a YouTube link on the Requests page: see what it is, then queue it for <see cref="YouTubeDownloadService"/>.
    /// YouTube downloads don't count towards the weekly request limit, which is there for Lidarr's searches.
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
        private const string NotFound = "Couldn't find anything to download at that link";

        public async Task<Result<GetYouTubeInfoDto>> GetInfo(string url)
        {
            var info = await LookUp(url);

            if (!info.Success)
            {
                return Forward<GetYouTubeInfoDto>(info);
            }

            var isPlaylist = IsPlaylist(info.Value);
            var total = isPlaylist ? info.Value.PlaylistCount ?? info.Value.Entries.Length : 1;

            return Result.Ok(new GetYouTubeInfoDto
            {
                Title = TitleOf(info.Value),
                Channel = ChannelOf(info.Value),
                ThumbnailUrl = ThumbnailOf(info.Value),
                IsPlaylist = isPlaylist,
                DurationSeconds = isPlaylist || info.Value.Duration == null ? null : (int)Math.Round(info.Value.Duration.Value),
                ItemCount = Math.Min(total, MaxPlaylistItems),
                TotalCount = total > MaxPlaylistItems ? total : null
            });
        }

        public async Task<Result<DownloadYouTubeDto>> Download(DownloadYouTubeRequest request)
        {
            var url = request.Url.Trim();

            if (await context.YouTubeDownloads.AnyAsync(x => x.Url == url && (x.Status == YouTubeDownloadStatus.Queued || x.Status == YouTubeDownloadStatus.Downloading)))
            {
                return Result.ConflictFail<DownloadYouTubeDto>("That's already downloading");
            }

            var info = await LookUp(url);

            if (!info.Success)
            {
                return Forward<DownloadYouTubeDto>(info);
            }

            var isPlaylist = IsPlaylist(info.Value);
            var download = new YouTubeDownload
            {
                UserId = currentUserHelper.UserId,
                Url = url,
                Title = Truncate(TitleOf(info.Value), 512),
                Channel = ChannelOf(info.Value) is { } channel ? Truncate(channel, 512) : null,
                ThumbnailUrl = ThumbnailOf(info.Value) is { Length: <= 2048 } thumbnail ? thumbnail : null,
                ItemCount = isPlaylist ? Math.Min(info.Value.PlaylistCount ?? info.Value.Entries.Length, MaxPlaylistItems) : 1,
                Status = YouTubeDownloadStatus.Queued,
                RequestedAt = timeProvider.GetUtcNow().UtcDateTime
            };

            await context.YouTubeDownloads.AddAsync(download);
            await context.SaveChangesAsync();

            backgroundJobClient.Enqueue<IYouTubeDownloadService>(x => x.RunDownload(download.Id));
            Log.Information($"[YouTube] User {download.UserId} queued {download.Title} ({download.ItemCount} item(s))");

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

        /// <summary>The checks both endpoints share: set up, a YouTube link, and something there to download</summary>
        private async Task<Result<YtDlpInfo>> LookUp(string url)
        {
            if (!ytDlpClient.IsConfigured)
            {
                return Result.Fail<YtDlpInfo>(NotSetUp);
            }

            if (!url.IsYouTubeUrl())
            {
                return Result.Fail<YtDlpInfo>(NotYouTube);
            }

            var info = await ytDlpClient.GetInfo(url.Trim());

            if (info == null || (IsPlaylist(info) && info.Entries.Length == 0 && (info.PlaylistCount ?? 0) == 0))
            {
                return Result.NotFoundFail<YtDlpInfo>(NotFound);
            }

            return Result.Ok(info);
        }

        /// <summary>LookUp's failures are a bad link (400) or nothing there (404)</summary>
        private static Result<T> Forward<T>(Result failed) =>
            failed.ErrorType == ResultErrorType.NotFound ? Result.NotFoundFail<T>(failed.Error) : Result.Fail<T>(failed.Error);

        private static bool IsPlaylist(YtDlpInfo info) => string.Equals(info.Type, "playlist", StringComparison.OrdinalIgnoreCase);

        private static string TitleOf(YtDlpInfo info) => info.Track ?? info.Title ?? info.Id;

        private static string? ChannelOf(YtDlpInfo info) =>
            (info.Artist ?? info.Channel ?? info.Uploader)?.Replace(" - Topic", "", StringComparison.Ordinal);

        private static string? ThumbnailOf(YtDlpInfo info) =>
            info.Thumbnail
            ?? info.Thumbnails.LastOrDefault(x => x.Url != null)?.Url
            ?? info.Entries.FirstOrDefault()?.Thumbnails.LastOrDefault(x => x.Url != null)?.Url;

        private static string Truncate(string value, int length) => value.Length <= length ? value : value[..length];
    }
}
