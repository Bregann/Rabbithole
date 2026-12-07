using Rabbithole.Domain.DTOs.Lyrics.Responses;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Lyrics;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Lrclib;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Lyrics
{
    /// <summary>
    /// Lyrics come from Navidrome first (embedded in the file, or a .lrc beside it), then LRCLIB. Synced lyrics win over plain
    /// ones. Either source failing only means no lyrics: they're never worth an error on the now playing screen.
    /// </summary>
    public class LyricsService(INavidromeClient navidromeClient, ILrclibClient lrclibClient, ICurrentUserHelper currentUserHelper) : ILyricsService
    {
        public async Task<Result<GetLyricsDto>> GetLyrics(string songId)
        {
            var credentials = await currentUserHelper.GetCredentials();
            var song = await navidromeClient.GetSong(credentials, songId);

            if (song == null)
            {
                return Result.NotFoundFail<GetLyricsDto>("Song not found");
            }

            var lyrics = await GetNavidromeLyrics(credentials, songId) ?? await GetLrclibLyrics(song) ?? NoLyrics();
            return Result.Ok(lyrics);
        }

        private async Task<GetLyricsDto?> GetNavidromeLyrics(NavidromeCredentials credentials, string songId)
        {
            NavidromeStructuredLyrics[]? found;

            try
            {
                found = await navidromeClient.GetLyrics(credentials, songId);
            }
            catch (ExternalServiceException ex)
            {
                // Older Navidromes don't have getLyricsBySongId
                Log.Warning($"[Lyrics] Navidrome lyrics failed for {songId}: {ex.Message}");
                return null;
            }

            var best = found?
                .Where(x => x.Line.Any(line => !string.IsNullOrWhiteSpace(line.Value)))
                .OrderByDescending(x => x.Synced && x.Line.All(line => line.Start != null))
                .FirstOrDefault();

            if (best == null)
            {
                return null;
            }

            var synced = best.Synced && best.Line.All(line => line.Start != null);
            var offset = best.Offset ?? 0;

            return new GetLyricsDto
            {
                Source = LyricsSource.Navidrome,
                Synced = synced,
                Instrumental = false,
                Lines = synced
                    ? [.. best.Line.Select(x => new LyricsLineItem { StartMs = Math.Max(0, x.Start!.Value - offset), Text = x.Value.Trim() }).OrderBy(x => x.StartMs)]
                    : string.Join('\n', best.Line.Select(x => x.Value)).ParsePlainLyrics()
            };
        }

        private async Task<GetLyricsDto?> GetLrclibLyrics(NavidromeSong song)
        {
            if (string.IsNullOrWhiteSpace(song.Artist))
            {
                return null;
            }

            try
            {
                var track = await lrclibClient.GetLyrics(song.Artist, song.Title, song.Album ?? "", song.Duration);

                if (track == null)
                {
                    return null;
                }

                if (track.Instrumental)
                {
                    return new GetLyricsDto { Source = LyricsSource.Lrclib, Synced = false, Instrumental = true };
                }

                var syncedLines = track.SyncedLyrics?.ParseLrc() ?? [];

                if (syncedLines.Any(x => x.Text.Length > 0))
                {
                    return new GetLyricsDto { Source = LyricsSource.Lrclib, Synced = true, Instrumental = false, Lines = syncedLines };
                }

                var plainLines = track.PlainLyrics?.ParsePlainLyrics() ?? [];
                return plainLines.Length == 0
                    ? null
                    : new GetLyricsDto { Source = LyricsSource.Lrclib, Synced = false, Instrumental = false, Lines = plainLines };
            }
            catch (ExternalServiceException ex)
            {
                Log.Warning($"[Lyrics] LRCLIB failed for {song.Id}: {ex.Message}");
                return null;
            }
        }

        private static GetLyricsDto NoLyrics() => new() { Source = LyricsSource.None, Synced = false, Instrumental = false };
    }
}
