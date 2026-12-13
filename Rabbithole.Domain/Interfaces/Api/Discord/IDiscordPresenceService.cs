using Rabbithole.Domain.DTOs.Discord.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Discord
{
    /// <summary>What the desktop app needs to show the signed-in user's song on Discord</summary>
    public interface IDiscordPresenceService
    {
        GetDiscordSettingsDto GetDiscordSettings();

        Result<GetPresenceCoverDto> GetPresenceCover(string coverArtId);
    }
}
