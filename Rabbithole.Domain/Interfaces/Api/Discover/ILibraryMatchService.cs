using Rabbithole.Domain.DTOs.Discover;
using Rabbithole.Domain.DTOs.Navidrome;

namespace Rabbithole.Domain.Interfaces.Api.Discover
{
    /// <summary>Finds songs from other services (ListenBrainz) in the signed-in user's library</summary>
    public interface ILibraryMatchService
    {
        /// <summary>The library song for each query, in the same order; null where the library doesn't have it</summary>
        Task<NavidromeSong?[]> MatchSongs(SongMatchQuery[] queries);
    }
}
