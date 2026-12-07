using Rabbithole.Domain.DTOs.AudioMuse;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.AudioMuse;
using Rabbithole.Domain.Interfaces.Helpers.Settings;
using Serilog;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Rabbithole.Domain.Helpers.AudioMuse
{
    /// <summary>
    /// AudioMuse-AI's similarity API. Does nothing until the AudioMuseUrl environmental setting is added; the API token
    /// is only needed when AudioMuse's authentication is on.
    /// </summary>
    public class AudioMuseClient(HttpClient httpClient, IEnvironmentalSettingHelper environmentalSettingHelper) : IAudioMuseClient
    {
        private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        };

        public async Task<AudioMuseSimilarTrack[]?> GetSimilarTracks(string songId, int count)
        {
            var baseUrl = GetSetting(EnvironmentalSettingEnum.AudioMuseUrl);

            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                return null;
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl.TrimEnd('/')}/api/similar_tracks?item_id={Uri.EscapeDataString(songId)}&n={count}");
            var token = GetSetting(EnvironmentalSettingEnum.AudioMuseApiToken);

            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            using var response = await Send(request);

            // AudioMuse answers 404 for a song it hasn't analysed, or one it has nothing similar to
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                Log.Warning($"[AudioMuse] similar_tracks returned HTTP {(int)response.StatusCode}");
                throw new ExternalServiceException($"AudioMuse similar_tracks returned HTTP {(int)response.StatusCode}");
            }

            var body = await response.Content.ReadAsStringAsync();

            try
            {
                return JsonSerializer.Deserialize<AudioMuseSimilarTrack[]>(body, _jsonOptions)
                    ?? throw new ExternalServiceException("AudioMuse similar_tracks returned an empty response");
            }
            catch (JsonException ex)
            {
                throw new ExternalServiceException("AudioMuse similar_tracks returned something that isn't a list of songs", ex);
            }
        }

        private async Task<HttpResponseMessage> Send(HttpRequestMessage request)
        {
            try
            {
                return await httpClient.SendAsync(request);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                Log.Error(ex, "[AudioMuse] Could not reach AudioMuse");
                throw new ExternalServiceException("Could not reach AudioMuse", ex);
            }
        }

        /// <summary>AudioMuse is optional, so its settings may not be in the table at all</summary>
        private string? GetSetting(EnvironmentalSettingEnum key)
        {
            try
            {
                return environmentalSettingHelper.GetEnvironmentalSettingValue(key);
            }
            catch (KeyNotFoundException)
            {
                return null;
            }
        }
    }
}
