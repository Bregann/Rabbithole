using Rabbithole.Domain.DTOs.WrapUp.Requests;
using Rabbithole.Domain.DTOs.WrapUp.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.WrapUp
{
    public interface IWrapUpPlaylistService
    {
        /// <summary>
        /// Saves the year's most played songs that are in the library as a Navidrome playlist ("Your top songs 2026").
        /// Saving again updates the same playlist
        /// </summary>
        Task<Result<SaveWrapUpPlaylistDto>> SaveTopSongs(SaveWrapUpPlaylistRequest request);
    }
}
