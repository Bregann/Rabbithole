using Rabbithole.Domain.DTOs.ElevenLabs;
using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.ElevenLabs;
using Rabbithole.Domain.Interfaces.Helpers.Stations;
using Serilog;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rabbithole.Domain.Helpers.ElevenLabs
{
    /// <summary>
    /// ElevenLabs speaks the station host's lines, as 128 kbps MP3 (constant bit rate, so the length follows from the size).
    /// Needs the ElevenLabsApiKey setting. Every line is spoken once and kept, so the credits only go on new lines. The
    /// subscription says how many characters are left, so the host can stop before a paid plan starts billing past its limit
    /// </summary>
    public class ElevenLabsClient(HttpClient httpClient, IStationHostSettingsHelper settingsHelper) : IElevenLabsClient
    {
        private const string BaseUrl = "https://api.elevenlabs.io/v1/text-to-speech/";
        private const string SubscriptionUrl = "https://api.elevenlabs.io/v1/user/subscription";
        private const int BytesPerSecond = 128_000 / 8;

        public async Task<HostSpeech?> Speak(string text, string voiceId, string modelId)
        {
            var apiKey = ApiKey();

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
                var error = ErrorDetail(await response.Content.ReadAsStringAsync());
                Log.Warning($"[Stations] ElevenLabs returned HTTP {(int)response.StatusCode}: {error}");

                // Out of characters comes back as an error whose status is quota_exceeded
                if (error.Contains("quota_exceeded", StringComparison.OrdinalIgnoreCase))
                {
                    throw new VoiceQuotaExceededException("ElevenLabs has no characters left this month");
                }

                if (response.StatusCode == HttpStatusCode.PaymentRequired)
                {
                    throw new VoiceRefusedException($"ElevenLabs needs a paid plan for this voice or model: {error}");
                }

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

        public async Task<ElevenLabsSubscription?> GetSubscription()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, SubscriptionUrl);
            request.Headers.Add("xi-api-key", ApiKey());

            using var response = await Send(request);

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                Log.Warning($"[Stations] The ElevenLabs key can't read the subscription (HTTP {(int)response.StatusCode})");
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new ExternalServiceException($"ElevenLabs returned HTTP {(int)response.StatusCode} for the subscription");
            }

            try
            {
                return await response.Content.ReadFromJsonAsync<ElevenLabsSubscription>()
                    ?? throw new ExternalServiceException("ElevenLabs returned an empty subscription");
            }
            catch (JsonException ex)
            {
                throw new ExternalServiceException("ElevenLabs returned a subscription we couldn't read", ex);
            }
        }

        /// <summary>ElevenLabs' own status and message ({"detail":{"status":...,"message":...}}), so the log says why</summary>
        private static string ErrorDetail(string body)
        {
            try
            {
                using var json = JsonDocument.Parse(body);

                if (json.RootElement.ValueKind == JsonValueKind.Object && json.RootElement.TryGetProperty("detail", out var detail))
                {
                    if (detail.ValueKind == JsonValueKind.String)
                    {
                        return detail.GetString() ?? "";
                    }

                    if (detail.ValueKind == JsonValueKind.Object)
                    {
                        var status = detail.TryGetProperty("status", out var statusElement) ? statusElement.ToString() : "";
                        var message = detail.TryGetProperty("message", out var messageElement) ? messageElement.ToString() : "";
                        return $"{status} {message}".Trim();
                    }
                }
            }
            catch (JsonException)
            {
            }

            return body.Length > 200 ? body[..200] : body;
        }

        private string ApiKey()
        {
            var apiKey = settingsHelper.GetOptionalSetting(EnvironmentalSettingEnum.ElevenLabsApiKey);
            return apiKey.Length > 0 ? apiKey : throw new ExternalServiceException("The ElevenLabsApiKey setting is missing, so the host can't speak");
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
