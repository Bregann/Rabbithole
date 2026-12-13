using Rabbithole.Domain.DTOs.Playlists.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Playlists
{
    public interface IPlaylistSuggestionsService
    {
        /// <summary>"Songs that fit this playlist": similar songs to a spread of the playlist's songs, leaving out what it has</summary>
        Task<Result<GetPlaylistSuggestionsDto>> GetPlaylistSuggestions(string playlistId);
    }
}
