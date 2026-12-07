using Rabbithole.Domain.DTOs.Discover.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Discover
{
    public interface IMadeForYouService
    {
        /// <summary>One of the user's ListenBrainz playlists, with each song matched to the library</summary>
        Task<Result<GetMadeForYouPlaylistDto>> GetMadeForYouPlaylist(string playlistId);
    }
}
