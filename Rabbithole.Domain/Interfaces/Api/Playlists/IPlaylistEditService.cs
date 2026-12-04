using Rabbithole.Domain.DTOs.Playlists.Requests;
using Rabbithole.Domain.DTOs.Playlists.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Playlists
{
    public interface IPlaylistEditService
    {
        Task<Result<CreatePlaylistDto>> CreatePlaylist(CreatePlaylistRequest request);
        Task<Result> RenamePlaylist(RenamePlaylistRequest request);
        Task<Result> DeletePlaylist(DeletePlaylistRequest request);
        Task<Result> AddSongsToPlaylist(AddSongsToPlaylistRequest request);
        Task<Result> RemoveSongFromPlaylist(RemoveSongFromPlaylistRequest request);
        Task<Result> ReorderPlaylist(ReorderPlaylistRequest request);
    }
}
