using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Api.Stations;
using Rabbithole.Domain.Interfaces.Helpers.ElevenLabs;
using Rabbithole.Domain.Interfaces.Helpers.Stations;

namespace Rabbithole.Domain.Services.Stations
{
    /// <summary>
    /// Speaks the host's lines through ElevenLabs without going past the plan's characters: paid plans can carry on past the
    /// limit and bill for it, so the voice stops a line short of the limit and rests until the month resets. Only a couple
    /// of lines are spoken at once, to stay inside the plan's limit on requests running together
    /// </summary>
    public class StationVoiceService(
        IElevenLabsClient elevenLabsClient,
        IStationVoicePauseHelper pauseHelper,
        IStationVoiceGateHelper gateHelper,
        IStationHostSettingsHelper settingsHelper,
        TimeProvider timeProvider) : IStationVoiceService
    {
        // A line is under 45 words; this is a generous ceiling so the last line of the month never tips it over
        private const int CharactersKeptBack = 500;

        // When ElevenLabs doesn't say when the month resets, or the allowance can't be read, look again after this
        private static readonly TimeSpan _restWhenUnknown = TimeSpan.FromHours(6);

        // A plan, voice or model ElevenLabs won't use: likely fixed by changing a setting or the plan, so look again in an hour
        private static readonly TimeSpan _restWhenRefused = TimeSpan.FromHours(1);

        // A key without User read access is a setting to fix, not a spent month, so look again soon after it's fixed
        private static readonly TimeSpan _restWhenUnreadable = TimeSpan.FromMinutes(10);

        public async Task<bool> CanSpeak()
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;

            if (pauseHelper.IsPaused(now))
            {
                return false;
            }

            var subscription = await elevenLabsClient.GetSubscription();

            if (subscription == null)
            {
                pauseHelper.PauseUntil(now + _restWhenUnreadable, "the ElevenLabs key can't read the subscription, so the characters left can't be checked (give the key User read access)");
                return false;
            }

            if (subscription.CharacterLimit is not { } limit || limit - subscription.CharacterCount >= CharactersKeptBack)
            {
                return true;
            }

            var resetsAt = subscription.NextCharacterCountResetUnix is { } reset && DateTimeOffset.FromUnixTimeSeconds(reset).UtcDateTime > now
                ? DateTimeOffset.FromUnixTimeSeconds(reset).UtcDateTime
                : now + _restWhenUnknown;

            pauseHelper.PauseUntil(resetsAt, $"ElevenLabs has {Math.Max(0, limit - subscription.CharacterCount)} of {limit} characters left this month");
            return false;
        }

        public async Task<HostSpeech?> Speak(string text, string voiceId)
        {
            try
            {
                return await gateHelper.Run(() => elevenLabsClient.Speak(text, voiceId, settingsHelper.GetVoiceModelId()));
            }
            catch (VoiceQuotaExceededException)
            {
                pauseHelper.PauseUntil(timeProvider.GetUtcNow().UtcDateTime + _restWhenUnknown, "ElevenLabs says this month's characters are used up");
                throw;
            }
            catch (VoiceRefusedException ex)
            {
                pauseHelper.PauseUntil(timeProvider.GetUtcNow().UtcDateTime + _restWhenRefused, ex.Message);
                throw;
            }
        }
    }
}
