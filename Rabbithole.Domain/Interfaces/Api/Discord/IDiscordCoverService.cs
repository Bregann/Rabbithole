using Rabbithole.Domain.DTOs.Library;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Discord
{
    /// <summary>Discord fetching a presence cover. The code stands in for sign-in and grants only that cover</summary>
    public interface IDiscordCoverService
    {
        Task<Result<CoverArtResult>> GetPresenceCoverArt(string code);
    }
}
