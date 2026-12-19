using Rabbithole.Domain.DTOs.ElevenLabs;
using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.ElevenLabs;
using Rabbithole.Domain.Interfaces.Helpers.Stations;
using Serilog;
using System.Net;
using System.Net.Http.Json;

namespace Rabbithole.Domain.Helpers.ElevenLabs
{
    /// <summary>
    /// ElevenLabs speaks the station host's lines, as 128 kbps MP3 (constant bit rate, so the length follows from the size).
    /// Needs the ElevenLabsApiKey setting. Every line is spoken once and kept, so the credits only go on new lines
    /// </summary>
    public class ElevenLabsClient(HttpClient httpClient, IStationHostSettingsHelper settingsHelper) : IElevenLabsClient
    {
        private const string BaseUrl = "https://api.elevenlabs.io/v1/text-to-speech/";
        private const int BytesPerSecond = 128_000 / 8;

        public async Task<HostSpeech?> Speak(string text, string voiceId, string modelId)
        {
            var apiKey = settingsHelper.GetOptionalSetting(EnvironmentalSettingEnum.ElevenLabsApiKey);

            if (apiKey.Length == 0)
            {
                throw new ExternalServiceException("The ElevenLabsApiKey setting is missing, so the host can't speak");
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}{Uri.EscapeDataString(voiceId)}?output_format=mp3_44100_128")
            {
                Content = JsonContent.Create(new ElevenLabsTextToSpeechRequest { Text = text, ModelId = modelId })
            };
            request.Headers.Add("xi-api-key", apiKey);

            using var response = await Send(request);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                Log.Warning($"[Stations] ElevenLabs doesn't know the voice {voiceId}");
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                Log.Warning($"[Stations] ElevenLabs returned HTTP {(int)response.StatusCode}");
                throw new ExternalServiceException($"ElevenLabs returned HTTP {(int)response.StatusCode}");
            }

            var data = await response.Content.ReadAsByteArrayAsync();

            if (data.Length == 0)
            {
                throw new ExternalServiceException("ElevenLabs returned no audio");
            }

            return new HostSpeech
            {
                Data = data,
                ContentType = "audio/mpeg",
                DurationSeconds = Math.Max(1, (int)Math.Ceiling(data.Length / (double)BytesPerSecond))
            };
        }

        private async Task<HttpResponseMessage> Send(HttpRequestMessage request)
        {
            try
            {
                return await httpClient.SendAsync(request);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                Log.Error(ex, "[Stations] Could not reach ElevenLabs");
                throw new ExternalServiceException("Could not reach ElevenLabs", ex);
            }
        }
    }
}
