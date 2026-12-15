using Rabbithole.Domain.DTOs.Settings.Requests;
using Rabbithole.Domain.DTOs.Settings.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Settings
{
    public interface IAccountSettingsService
    {
        Task<GetAccountSettingsDto> GetAccountSettings();

        /// <summary>Links the ListenBrainz account once ListenBrainz confirms it exists, or unlinks it when the username is blank</summary>
        Task<Result> UpdateListenBrainzUsername(UpdateListenBrainzUsernameRequest request);

        /// <summary>Whether radio leaves out live recordings</summary>
        Task<Result> UpdateRadioSettings(UpdateRadioSettingsRequest request);
    }
}
