using Rabbithole.Domain.DTOs.YouTube;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Helpers.Processes;
using Rabbithole.Domain.Interfaces.Helpers.Settings;
using Rabbithole.Domain.Interfaces.Helpers.YouTube;
using Serilog;
using System.Diagnostics;
using System.Text.Json;

namespace Rabbithole.Domain.Helpers.YouTube
{
    /// <summary>
    /// Runs yt-dlp (on the PATH in the API image, with ffmpeg and the Deno runtime it needs for YouTube). Files are saved
    /// the way MeTube saves them, "title.m4a" straight in the folder, tagged from YouTube's details so Navidrome files them
    /// under the right artist.
    /// </summary>
    public class YtDlpClient(IProcessRunner processRunner, IEnvironmentalSettingHelper environmentalSettingHelper) : IYtDlpClient
    {
        public const string ExecutableName = "yt-dlp";

        private static readonly TimeSpan _infoTimeout = TimeSpan.FromMinutes(2);
        private static readonly TimeSpan _downloadTimeout = TimeSpan.FromHours(3);
        private static readonly TimeSpan _updateTimeout = TimeSpan.FromMinutes(5);

        /// <summary>yt-dlp's errors for a link that's fine but has nothing to download, rather than yt-dlp itself failing</summary>
        private static readonly string[] _notFoundErrors =
        [
            "Video unavailable", "Private video", "This video is not available", "This video has been removed", "Unsupported URL",
            "Incomplete YouTube ID", "does not exist", "is not a valid URL", "This playlist", "members-only", "Sign in to confirm your age"
        ];

        public bool IsConfigured => !string.IsNullOrWhiteSpace(GetDownloadPath());

        public async Task<YtDlpInfo?> GetInfo(string url)
        {
            var stopwatch = Stopwatch.StartNew();
            var result = await processRunner.Run(ExecutableName, ["--dump-single-json", "--flat-playlist", "--no-playlist", "--no-warnings", "--", url], _infoTimeout);

            // Solving YouTube's JavaScript challenge makes this slow; logged so a slow server shows up in the log
            Log.Information($"[YouTube] Read {url} in {stopwatch.Elapsed.TotalSeconds:0.0}s (exit code {result.ExitCode})");

            if (result.ExitCode != 0)
            {
                var error = result.Error.FirstError();

                if (error != null && _notFoundErrors.Any(x => error.Contains(x, StringComparison.OrdinalIgnoreCase)))
                {
                    return null;
                }

                throw new ExternalServiceException($"yt-dlp couldn't read that link: {error ?? $"exit code {result.ExitCode}"}");
            }

            try
            {
                return JsonSerializer.Deserialize<YtDlpInfo>(result.Output)
                    ?? throw new ExternalServiceException("yt-dlp printed nothing for that link");
            }
            catch (JsonException ex)
            {
                throw new ExternalServiceException("yt-dlp's details for that link weren't readable", ex);
            }
        }

        public void CheckDownloadFolder()
        {
            var folder = GetDownloadFolder();
            var check = Path.Combine(folder, ".rabbithole-write-check");

            try
            {
                File.WriteAllText(check, "");
                File.Delete(check);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                // The API runs as a normal user (uid 1654), which a folder made by another container may not let write
                throw new ExternalServiceException($"Rabbithole can't save into the YouTube folder ({folder}). Let the container's user (uid 1654) write to it", ex);
            }
        }

        public async Task<YtDlpDownloadResult> Download(string url, int maxItems, Action<double> onProgress)
        {
            var folder = GetDownloadFolder();

            var saved = 0;
            var result = await processRunner.Run(ExecutableName, BuildDownloadArguments(url, folder, maxItems), _downloadTimeout, line =>
            {
                if (line.IsSavedLine())
                {
                    Interlocked.Increment(ref saved);
                }
                else if (line.ParseProgress() is { } progress)
                {
                    onProgress(progress);
                }
            });

            return new YtDlpDownloadResult
            {
                SavedCount = saved,
                Error = result.ExitCode == 0 ? null : result.Error.FirstError() ?? $"yt-dlp stopped with exit code {result.ExitCode}"
            };
        }

        /// <summary>The download folder, which must be set up and mounted</summary>
        private string GetDownloadFolder()
        {
            var folder = GetDownloadPath();

            if (string.IsNullOrWhiteSpace(folder))
            {
                throw new InvalidOperationException("YouTube downloads aren't set up: add the YouTubeDownloadPath setting");
            }

            if (!Directory.Exists(folder))
            {
                throw new ExternalServiceException($"The YouTube download folder ({folder}) isn't there. Check it's mounted into the container");
            }

            return folder;
        }

        public async Task Update()
        {
            var result = await processRunner.Run(ExecutableName, ["--update"], _updateTimeout);
            var output = result.Output.Trim().Split('\n').LastOrDefault() ?? "";

            if (result.ExitCode == 0)
            {
                Log.Information($"[YouTube] yt-dlp update: {output}");
            }
            else
            {
                Log.Warning($"[YouTube] yt-dlp couldn't update itself: {result.Error.FirstError() ?? output}");
            }
        }

        public static List<string> BuildDownloadArguments(string url, string folder, int maxItems)
        {
            return
            [
                // Audio only: YouTube's AAC stream as it is where there is one, so nothing is re-encoded
                "--format", "bestaudio[ext=m4a]/bestaudio/best",
                "--extract-audio", "--audio-format", "m4a",
                // Tags and cover art for Navidrome. Most videos have no album, so a single is its own album and a playlist's
                // videos share the playlist's name; " - Topic" is YouTube's name for an artist's automatic channel
                "--replace-in-metadata", "uploader,channel,artist", " - Topic$", "",
                "--parse-metadata", "%(album,playlist_title,title)s:%(album)s",
                "--embed-metadata", "--embed-thumbnail", "--convert-thumbnails", "jpg",
                // A video link with a playlist on it (...&list=...) is just the video; a playlist link is capped
                "--no-playlist", "--playlist-end", maxItems.ToString(),
                "--ignore-errors", "--no-overwrites", "--no-mtime", "--no-warnings",
                "--paths", folder, "--output", "%(title)s.%(ext)s",
                // Machine-readable lines for progress and each file saved (see YtDlpOutputExtensions)
                "--quiet", "--progress", "--newline",
                "--progress-template",
                $"download:{YtDlpOutputExtensions.ProgressPrefix}%(progress.downloaded_bytes)s %(progress.total_bytes,progress.total_bytes_estimate)s %(info.playlist_index)s %(info.n_entries)s",
                "--print", $"after_move:{YtDlpOutputExtensions.SavedPrefix}%(filepath)s",
                "--", url
            ];
        }

        private string? GetDownloadPath()
        {
            try
            {
                return environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.YouTubeDownloadPath);
            }
            catch (KeyNotFoundException)
            {
                return null;
            }
        }
    }
}
