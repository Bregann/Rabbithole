using Rabbithole.Domain.DTOs.Discover.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Discover
{
    public interface IArtistGraphService
    {
        /// <summary>The Rabbithole graph around an artist, by Deezer id or by name, with the library's artists marked</summary>
        Task<Result<GetArtistGraphDto>> GetArtistGraph(string? artistName, long? deezerArtistId);
    }
}
