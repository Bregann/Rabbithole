using Rabbithole.Domain.DTOs.Library;
using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Player
{
    /// <summary>Serves a cast link to a speaker: no sign-in, the link's token says which song and whose library</summary>
    public interface IPlayerCastStreamService
    {
        Task<Result<StreamResult>> CastStream(string token, string? range);
        Task<Result<CoverArtResult>> CastCoverArt(string token);
    }
}
