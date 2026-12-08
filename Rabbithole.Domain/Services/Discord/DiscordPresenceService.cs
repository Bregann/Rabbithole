using Rabbithole.Domain.DTOs.Discord.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Api.Discord;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Discord;
using Rabbithole.Domain.Interfaces.Helpers.Http;
using Rabbithole.Domain.Interfaces.Helpers.Settings;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Discord
{
    /// <summary>
    /// The Discord application to show songs as, and cover links for it. The links point at the address the app reached
    /// the API on, so Discord can only show covers when that address is public
    /// </summary>
    public class DiscordPresenceService(IEnvironmentalSettingHelper environmentalSettingHelper, IPresenceCoverStore presenceCoverStore, ICurrentUserHelper currentUserHelper, IRequestUrlHelper requestUrlHelper) : IDiscordPresenceService
    {
        public GetDiscordSettingsDto GetDiscordSettings()
        {
            string? clientId;

            try
            {
                clientId = environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.DiscordClientId);
            }
            catch (KeyNotFoundException)
            {
                clientId = null;
            }

            return new GetDiscordSettingsDto { ClientId = string.IsNullOrWhiteSpace(clientId) ? null : clientId.Trim() };
        }

        public Result<GetPresenceCoverDto> GetPresenceCover(string coverArtId)
        {
            if (string.IsNullOrWhiteSpace(coverArtId))
            {
                return Result.Fail<GetPresenceCoverDto>("Choose a cover to show");
            }

            var code = presenceCoverStore.Add(currentUserHelper.UserId, coverArtId);
            return Result.Ok(new GetPresenceCoverDto { CoverArtUrl = $"{requestUrlHelper.GetBaseUrl()}/api/Discord/PresenceCoverArt?code={code}" });
        }
    }
}
