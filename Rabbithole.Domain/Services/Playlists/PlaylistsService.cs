using Rabbithole.Domain.DTOs.Playlists.Responses;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Playlists;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Playlists
{
    public class PlaylistsService(INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : IPlaylistsService
    {
        public async Task<GetPlaylistsDto> GetPlaylists()
        {
            var credentials = await currentUserHelper.GetCredentials();
            var playlists = await navidromeClient.GetPlaylists(credentials);

            return new GetPlaylistsDto { Playlists = [.. playlists.OrderBy(x => x.Name).Select(x => x.ToPlaylistSummaryItem())] };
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
