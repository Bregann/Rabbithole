using Rabbithole.Domain.DTOs.Lrclib;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Lrclib;
using Rabbithole.Domain.Interfaces.Helpers.Settings;
using Serilog;
using System.Net;
using System.Text.Json;

namespace Rabbithole.Domain.Helpers.Lrclib
{
    /// <summary>
    /// LRCLIB, a free public lyrics database. Does nothing until the LrclibUrl environmental setting is added, because each
    /// lookup sends the song's title, artist and album to it
    /// </summary>
    public class LrclibClient(HttpClient httpClient, IEnvironmentalSettingHelper environmentalSettingHelper) : ILrclibClient
    {
        // LRCLIB asks clients to say who they are
        private const string UserAgent = "Rabbithole (self-hosted music player)";

        private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

        public async Task<LrclibTrack?> GetLyrics(string artist, string title, string album, int durationSeconds)
        {
            var baseUrl = GetBaseUrl();

            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                return null;
            }

            var query = $"artist_name={Uri.EscapeDataString(artist)}&track_name={Uri.EscapeDataString(title)}&album_name={Uri.EscapeDataString(album)}&duration={durationSeconds}";
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl.TrimEnd('/')}/api/get?{query}");
            request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);

            using var response = await Send(request);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                Log.Warning($"[Lrclib] get returned HTTP {(int)response.StatusCode}");
                throw new ExternalServiceException($"LRCLIB get returned HTTP {(int)response.StatusCode}");
            }

            var body = await response.Content.ReadAsStringAsync();

            try
            {
                return JsonSerializer.Deserialize<LrclibTrack>(body, _jsonOptions)
                    ?? throw new ExternalServiceException("LRCLIB get returned an empty response");
            }
            catch (JsonException ex)
            {
                throw new ExternalServiceException("LRCLIB get returned something that isn't a song", ex);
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
                Log.Error(ex, "[Lrclib] Could not reach LRCLIB");
                throw new ExternalServiceException("Could not reach LRCLIB", ex);
            }
        }

        /// <summary>LRCLIB is optional, so its setting may not be in the table at all</summary>
        private string? GetBaseUrl()
        {
            try
            {
                return environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.LrclibUrl);
            }
            catch (KeyNotFoundException)
            {
                return null;
            }
        }
    }
}
