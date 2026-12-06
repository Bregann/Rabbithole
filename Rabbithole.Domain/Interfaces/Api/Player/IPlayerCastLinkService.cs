using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.DTOs.Player.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Player
{
    /// <summary>Hands the signed-in user signed links to their songs, for a speaker to play</summary>
    public interface IPlayerCastLinkService
    {
        Result<GetCastLinksDto> GetCastLinks(GetCastLinksRequest request);
    }
}
