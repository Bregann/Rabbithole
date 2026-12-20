using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Playlists.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Playlists;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Playlists
{
    public class PlaylistsService(AppDbContext context, INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : IPlaylistsService
    {
        /// <summary>Sorted by name; each carries when it was made and when the user last played it, so the app can sort by those</summary>
        public async Task<GetPlaylistsDto> GetPlaylists()
        {
            var credentials = await currentUserHelper.GetCredentials();
            var playlists = await navidromeClient.GetPlaylists(credentials);
            var userId = currentUserHelper.UserId;

            var lastPlayed = await context.RecentPlays
                .Where(x => x.UserId == userId && x.Kind == RecentlyPlayedKind.Playlist)
                .ToDictionaryAsync(x => x.ItemId, x => x.PlayedAt);

            return new GetPlaylistsDto
            {
                Playlists = [.. playlists
                    .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(x =>
                    {
                        var item = x.ToPlaylistSummaryItem();
                        item.LastPlayedAt = lastPlayed.TryGetValue(x.Id, out var playedAt) ? playedAt : null;
                        return item;
                    })]
            };
        }

        public async Task<Result<GetPlaylistDto>> GetPlaylist(string playlistId)
        {
            var credentials = await currentUserHelper.GetCredentials();
            var playlist = await navidromeClient.GetPlaylist(credentials, playlistId);

            if (playlist == null)
            {
                return Result.NotFoundFail<GetPlaylistDto>("Playlist not found");
            }

            return Result.Ok(new GetPlaylistDto
            {
                Id = playlist.Id,
                Name = playlist.Name,
                Comment = playlist.Comment,
                CoverArtId = playlist.CoverArt,
                OwnerName = playlist.Owner ?? credentials.Username,
                CanEdit = playlist.Owner == null || string.Equals(playlist.Owner, credentials.Username, StringComparison.OrdinalIgnoreCase),
                SongCount = playlist.Entry.Length,
                DurationSeconds = playlist.Entry.Sum(x => x.Duration),
                Songs = [.. playlist.Entry.Select(x => x.ToSongItem())]
            });
        }
    }
}
