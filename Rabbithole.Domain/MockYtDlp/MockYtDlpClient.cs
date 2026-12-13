using Rabbithole.Domain.DTOs.YouTube;
using Rabbithole.Domain.Interfaces.Helpers.YouTube;

namespace Rabbithole.Domain.MockYtDlp
{
    /// <summary>
    /// DEBUG-only stand-in for yt-dlp, used when the YouTubeDownloadPath setting is empty. Any YouTube link is a video,
    /// or a three-video playlist when it has "playlist" in it; a link with "unavailable" in it has nothing there. Downloads
    /// take about ten seconds and save nothing, and one with "fail" in its link fails half way.
    /// </summary>
    public class MockYtDlpClient : IYtDlpClient
    {
        private const int Steps = 20;
        private static readonly TimeSpan _stepDelay = TimeSpan.FromMilliseconds(500);

        public bool IsConfigured => true;

        public Task<YtDlpInfo?> GetInfo(string url)
        {
            if (url.Contains("unavailable", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult<YtDlpInfo?>(null);
            }

            if (url.Contains("playlist", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult<YtDlpInfo?>(new YtDlpInfo
                {
                    Type = "playlist",
                    Id = "PLmock",
                    Title = "Late Night Sessions",
                    Channel = "Kestrel & Vine",
                    PlaylistCount = 3,
                    Entries =
                    [
                        new YtDlpInfo { Id = "mock-1", Title = "Satellite Heart (Live)", Duration = 241 },
                        new YtDlpInfo { Id = "mock-2", Title = "Ground Control (Live)", Duration = 263 },
                        new YtDlpInfo { Id = "mock-3", Title = "Weightless (Live)", Duration = 228 }
                    ]
                });
            }

            return Task.FromResult<YtDlpInfo?>(new YtDlpInfo
            {
                Type = "video",
                Id = "mock-video",
                Title = "Harbour Lights (Acoustic Session)",
                Channel = "The Lowlands - Topic",
                Duration = 214
            });
        }

        /// <summary>Saves nothing, so there's no folder to check</summary>
        public void CheckDownloadFolder()
        {
        }

        public async Task<YtDlpDownloadResult> Download(string url, int maxItems, Action<double> onProgress)
        {
            var fails = url.Contains("fail", StringComparison.OrdinalIgnoreCase);

            for (var step = 1; step <= Steps; step++)
            {
                await Task.Delay(_stepDelay);
                onProgress(step / (double)Steps);

                if (fails && step == Steps / 2)
                {
                    return new YtDlpDownloadResult { SavedCount = 0, Error = "Video unavailable. This video is no longer available" };
                }
            }

            return new YtDlpDownloadResult { SavedCount = maxItems };
        }

        public Task Update() => Task.CompletedTask;
    }
}
