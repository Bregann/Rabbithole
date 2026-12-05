using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Playlists.Requests;
using Rabbithole.Domain.DTOs.Playlists.Responses;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Api.Playlists;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Playlists
{
    /// <summary>Changes are saved straight to Navidrome under the user's own account</summary>
    public class PlaylistEditService(INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : IPlaylistEditService
    {
        private const string NotFound = "Playlist not found";

        public async Task<Result<CreatePlaylistDto>> CreatePlaylist(CreatePlaylistRequest request)
        {
            var name = request.Name.Trim();

            if (name.Length == 0)
            {
                return Result.Fail<CreatePlaylistDto>("Give the playlist a name");
            }

            var credentials = await currentUserHelper.GetCredentials();
            var playlist = await navidromeClient.CreatePlaylist(credentials, name, request.SongIds)
                ?? throw new ExternalServiceException("Navidrome created the playlist but didn't return it");

            Log.Information($"[Playlists] {credentials.Username} created {playlist.Id}");
            return Result.Ok(new CreatePlaylistDto { Id = playlist.Id });
        }

        public async Task<Result> RenamePlaylist(RenamePlaylistRequest request)
        {
            var name = request.Name.Trim();

            if (name.Length == 0)
            {
                return Result.Fail("Give the playlist a name");
            }

            var credentials = await currentUserHelper.GetCredentials();
            return await navidromeClient.UpdatePlaylist(credentials, request.PlaylistId, name, [], [])
                ? Result.Ok()
                : Result.NotFoundFail(NotFound);
        }

        public async Task<Result> DeletePlaylist(DeletePlaylistRequest request)
        {
            var credentials = await currentUserHelper.GetCredentials();

            if (!await navidromeClient.DeletePlaylist(credentials, request.PlaylistId))
            {
                return Result.NotFoundFail(NotFound);
            }

            Log.Information($"[Playlists] {credentials.Username} deleted {request.PlaylistId}");
            return Result.Ok();
        }

        public async Task<Result> AddSongsToPlaylist(AddSongsToPlaylistRequest request)
        {
            if (request.SongIds.Length == 0)
            {
                return Result.Fail("Pick at least one song to add");
            }

            var credentials = await currentUserHelper.GetCredentials();
            return await navidromeClient.UpdatePlaylist(credentials, request.PlaylistId, null, request.SongIds, [])
                ? Result.Ok()
                : Result.NotFoundFail(NotFound);
        }

        public async Task<Result> RemoveSongFromPlaylist(RemoveSongFromPlaylistRequest request)
        {
            var credentials = await currentUserHelper.GetCredentials();
            var playlist = await navidromeClient.GetPlaylist(credentials, request.PlaylistId);

            if (playlist == null)
            {
                return Result.NotFoundFail(NotFound);
            }

            if (request.SongIndex < 0 || request.SongIndex >= playlist.Entry.Length)
            {
                return Result.Fail("That song isn't in the playlist any more");
            }

            await navidromeClient.UpdatePlaylist(credentials, request.PlaylistId, null, [], [request.SongIndex]);
            return Result.Ok();
        }

        public async Task<Result> ReorderPlaylist(ReorderPlaylistRequest request)
        {
            var credentials = await currentUserHelper.GetCredentials();
            var playlist = await navidromeClient.GetPlaylist(credentials, request.PlaylistId);

            if (playlist == null)
            {
                return Result.NotFoundFail(NotFound);
            }

            // A reorder must contain exactly the same songs, or it would silently add or drop some
            if (!SameSongs(playlist, request.SongIds))
            {
                return Result.ConflictFail("The playlist changed while you were editing it. Reload and try again");
            }

            await navidromeClient.ReplacePlaylistSongs(credentials, request.PlaylistId, request.SongIds);
            return Result.Ok();
        }

        private static bool SameSongs(NavidromePlaylist playlist, string[] songIds)
        {
            return playlist.Entry.Select(x => x.Id).Order().SequenceEqual(songIds.Order());
        }
    }
}
