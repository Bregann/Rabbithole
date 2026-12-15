using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Home;
using Rabbithole.Domain.DTOs.Home.Responses;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Shared;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Feedback;
using Rabbithole.Domain.Interfaces.Api.Home;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;

namespace Rabbithole.Domain.Services.Home
{
    public class HomeService(
        AppDbContext context,
        INavidromeClient navidromeClient,
        IBlocklistService blocklistService,
        ICurrentUserHelper currentUserHelper,
        IMemoryCache memoryCache) : IHomeService
    {
        /// <summary>
        /// Album and artist counts come from Navidrome's whole artist index, by far the slowest part of Home on a big
        /// library. They're kept against the song count, so a scan that adds or removes songs counts them again; a day
        /// at most otherwise
        /// </summary>
        private static readonly TimeSpan _countsLifetime = TimeSpan.FromDays(1);

        /// <summary>Enough albums to fill one row of a wide screen; the app shows as many as fit</summary>
        private const int ShelfSize = 20;
        private const int OnRepeatSize = 6;
        private const int ShuffleSize = 100;

        public async Task<GetHomeDto> GetHome()
        {
            var credentials = await currentUserHelper.GetCredentials();

            var scanStatusTask = navidromeClient.GetScanStatus(credentials);
            var countsTask = GetLibraryCounts(credentials, scanStatusTask);
            var newestTask = navidromeClient.GetAlbumList(credentials, NavidromeAlbumListType.Newest, 50, 0);
            var frequentTask = navidromeClient.GetAlbumList(credentials, NavidromeAlbumListType.Frequent, 4, 0);
            var playlistsTask = navidromeClient.GetPlaylists(credentials);

            await Task.WhenAll(scanStatusTask, countsTask, newestTask, frequentTask, playlistsTask);

            var counts = countsTask.Result;
            var newest = newestTask.Result;
            var weekAgo = DateTime.UtcNow.AddDays(-7);

            return new GetHomeDto
            {
                Stats = new HomeStatsItem
                {
                    SongCount = scanStatusTask.Result.Count,
                    AlbumCount = counts.AlbumCount,
                    ArtistCount = counts.ArtistCount,
                    NewThisWeekCount = newest.Count(x => x.Created > weekAgo)
                },
                RecentlyPlayed = await GetRecentlyPlayed(credentials, playlistsTask.Result),
                RecentlyAdded = [.. newest.Take(ShelfSize).Select(x => x.ToAlbumSummaryItem())],
                OnRepeat = await GetOnRepeat(credentials, frequentTask.Result)
            };
        }

        public async Task<GetShuffleDto> GetShuffle(ShuffleSource source)
        {
            var credentials = await currentUserHelper.GetCredentials();

            NavidromeSong[] songs;

            if (source == ShuffleSource.Liked)
            {
                // Liked songs were chosen by the user, so "Not for me" doesn't apply to them
                songs = [.. (await navidromeClient.GetStarred(credentials)).Song.OrderBy(_ => Random.Shared.Next()).Take(ShuffleSize)];
            }
            else
            {
                var blocklist = await blocklistService.GetBlocklist();
                songs = [.. (await navidromeClient.GetRandomSongs(credentials, ShuffleSize)).Where(x => !blocklist.IsBlocked(x))];
            }

            return new GetShuffleDto { Songs = [.. songs.Select(x => x.ToSongItem())] };
        }

        /// <summary>
        /// What the user started playing, newest first (RecentPlays). Playlists show their current name and length, as they
        /// change; a song played on its own comes with the song, so it can be played from Home. Anything no longer in the
        /// library is left out
        /// </summary>
        private async Task<RecentlyPlayedItem[]> GetRecentlyPlayed(NavidromeCredentials credentials, NavidromePlaylist[] playlists)
        {
            var userId = currentUserHelper.UserId;
            var plays = await context.RecentPlays
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.PlayedAt)
                .Take(ShelfSize)
                .Select(x => new RecentlyPlayedItem
                {
                    Kind = x.Kind,
                    Id = x.ItemId,
                    Name = x.Name,
                    Subtitle = x.Subtitle,
                    Meta = x.Meta,
                    CoverArtId = x.CoverArtId,
                    PlayedAt = x.PlayedAt
                })
                .ToArrayAsync();

            var playlistsById = playlists.ToDictionary(x => x.Id);
            var songIds = plays.Where(x => x.Kind == RecentlyPlayedKind.Song).Select(x => x.Id).ToArray();
            var songs = (await Task.WhenAll(songIds.Select(id => navidromeClient.GetSong(credentials, id))))
                .OfType<NavidromeSong>()
                .ToDictionary(x => x.Id);

            return [.. plays.Where(play =>
            {
                switch (play.Kind)
                {
                    case RecentlyPlayedKind.Playlist when playlistsById.TryGetValue(play.Id, out var playlist):
                        play.Name = playlist.Name;
                        play.Meta = playlist.SongCount.ToString();
                        play.CoverArtId = playlist.CoverArt;
                        return true;
                    case RecentlyPlayedKind.Playlist:
                        return false;
                    case RecentlyPlayedKind.Song when songs.TryGetValue(play.Id, out var song):
                        play.Song = song.ToSongItem();
                        return true;
                    case RecentlyPlayedKind.Song:
                        return false;
                    default:
                        return true;
                }
            })];
        }

        private async Task<LibraryCounts> GetLibraryCounts(NavidromeCredentials credentials, Task<NavidromeScanStatus> scanStatusTask)
        {
            var songCount = (await scanStatusTask).Count;

            var counts = await memoryCache.GetOrCreateAsync($"home-counts:{credentials.Username}:{songCount}", async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = _countsLifetime;
                var artists = await navidromeClient.GetArtists(credentials);

                return new LibraryCounts { AlbumCount = artists.Sum(x => x.AlbumCount), ArtistCount = artists.Length };
            });

            return counts!;
        }

        /// <summary>Subsonic has no "most played songs", so take the most played songs from the most played albums</summary>
        private async Task<SongItem[]> GetOnRepeat(NavidromeCredentials credentials, NavidromeAlbum[] frequentAlbums)
        {
            var albums = await Task.WhenAll(frequentAlbums.Select(x => navidromeClient.GetAlbum(credentials, x.Id)));

            return [.. albums
                .OfType<NavidromeAlbum>()
                .SelectMany(x => x.Song)
                .Where(x => x.PlayCount > 0)
                .OrderByDescending(x => x.PlayCount)
                .Take(OnRepeatSize)
                .Select(x => x.ToSongItem())];
        }
    }
}
