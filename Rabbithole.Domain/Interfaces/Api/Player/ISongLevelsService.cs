using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.DTOs.Player.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Player
{
    public interface ISongLevelsService
    {
        /// <summary>How loud each song is, for the ones already known</summary>
        Task<Result<GetSongLevelsDto>> GetSongLevels(GetSongLevelsRequest request);
    }
}
