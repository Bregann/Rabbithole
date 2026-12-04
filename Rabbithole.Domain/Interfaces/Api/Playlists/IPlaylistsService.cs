using Rabbithole.Domain.DTOs.Playlists.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Playlists
{
    public interface IPlaylistsService
    {
        Task<GetPlaylistsDto> GetPlaylists();
        Task<Result<GetPlaylistDto>> GetPlaylist(string playlistId);
    }
}
