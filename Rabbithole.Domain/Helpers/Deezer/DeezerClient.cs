using Rabbithole.Domain.DTOs.Deezer;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Deezer;
using Rabbithole.Domain.Interfaces.Helpers.Settings;
using Serilog;
using System.Net;
using System.Text.Json;

namespace Rabbithole.Domain.Helpers.Deezer
{
    /// <summary>
    /// Deezer's public API (no key). Does nothing until the DeezerUrl setting is added. Errors come back as HTTP 200 with
    /// an "error" object; code 800 means there's no such thing. Deezer allows about 50 requests every 5 seconds.
    /// </summary>
    public class DeezerClient(HttpClient httpClient, IEnvironmentalSettingHelper environmentalSettingHelper) : IDeezerClient
    {
        private const int NoDataCode = 800;

        private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        };

        public bool IsConfigured => !string.IsNullOrWhiteSpace(GetBaseUrl());

        public async Task<DeezerArtist[]> SearchArtists(string name, int limit)
        {
            var list = await GetList<DeezerArtist>("artist search", $"/search/artist?q={Uri.EscapeDataString(name)}&limit={limit}");
            return list ?? [];
        }

        public async Task<DeezerTrack[]> SearchTracks(string artistName, string title, int limit)
        {
            // Deezer's advanced search: artist:"..." track:"..."
            var query = $"artist:\"{artistName.Replace("\"", "")}\" track:\"{title.Replace("\"", "")}\"";
            var list = await GetList<DeezerTrack>("track search", $"/search/track?q={Uri.EscapeDataString(query)}&limit={limit}");
            return list ?? [];
        }

        public async Task<DeezerArtist?> GetArtist(long artistId)
        {
            var body = await Get("artist", $"/artist/{artistId}");
            using var document = ParseDocument("artist", body);

            return IsNoData("artist", document.RootElement) ? null : Deserialize<DeezerArtist>("artist", body);
        }

        public Task<DeezerArtist[]?> GetRelatedArtists(long artistId, int limit)
        {
            return GetList<DeezerArtist>("related artists", $"/artist/{artistId}/related?limit={limit}");
        }

        public Task<DeezerTrack[]?> GetTopTracks(long artistId, int limit)
        {
            return GetList<DeezerTrack>("top tracks", $"/artist/{artistId}/top?limit={limit}");
        }

        public async Task<DeezerPreview?> GetPreview(long trackId)
        {
            // Preview links are signed and expire, so each play asks for the track again to get a fresh one
            var body = await Get("track", $"/track/{trackId}");
            using var document = ParseDocument("track", body);

            if (IsNoData("track", document.RootElement))
            {
                return null;
            }

            var track = Deserialize<DeezerTrack>("track", body);

            if (string.IsNullOrWhiteSpace(track.Preview))
            {
                return null;
            }

            HttpResponseMessage response;

            try
            {
                response = await httpClient.GetAsync(track.Preview, HttpCompletionOption.ResponseHeadersRead);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                Log.Error(ex, "[Deezer] preview could not reach Deezer");
                throw new ExternalServiceException("Could not reach Deezer (preview)", ex);
            }

            if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)
            {
                response.Dispose();
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                response.Dispose();
                throw new ExternalServiceException($"Deezer preview returned HTTP {(int)response.StatusCode}");
            }

            return new DeezerPreview
            {
                Content = new ResponseOwningStream(await response.Content.ReadAsStreamAsync(), response),
                ContentType = response.Content.Headers.ContentType?.MediaType ?? "audio/mpeg",
                ContentLength = response.Content.Headers.ContentLength
            };
        }

        /// <summary>The list in "data", or null when Deezer has no such artist</summary>
        private async Task<T[]?> GetList<T>(string endpoint, string path)
        {
            var body = await Get(endpoint, path);
            using var document = ParseDocument(endpoint, body);

            return IsNoData(endpoint, document.RootElement) ? null : Deserialize<DeezerList<T>>(endpoint, body).Data;
        }

        private async Task<string> Get(string endpoint, string path)
        {
            var baseUrl = GetBaseUrl();

            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new InvalidOperationException("Deezer isn't set up: add the DeezerUrl setting");
            }

            try
            {
                using var response = await httpClient.GetAsync($"{baseUrl.TrimEnd('/')}{path}");
                var body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    Log.Warning($"[Deezer] {endpoint} returned HTTP {(int)response.StatusCode}: {body}");
                    throw new ExternalServiceException($"Deezer {endpoint} returned HTTP {(int)response.StatusCode}");
                }

                return body;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                Log.Error(ex, $"[Deezer] {endpoint} could not reach Deezer");
                throw new ExternalServiceException($"Could not reach Deezer ({endpoint})", ex);
            }
        }

        /// <summary>True for Deezer's "no data" error; any other error is exceptional</summary>
        private static bool IsNoData(string endpoint, JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("error", out var error))
            {
                return false;
            }

            var code = error.TryGetProperty("code", out var codeElement) && codeElement.TryGetInt32(out var value) ? value : 0;

            if (code == NoDataCode)
            {
                return true;
            }

            Log.Warning($"[Deezer] {endpoint} returned an error: {error}");
            throw new ExternalServiceException($"Deezer {endpoint} returned error {code}");
        }

        private static JsonDocument ParseDocument(string endpoint, string body)
        {
            try
            {
                return JsonDocument.Parse(body);
            }
            catch (JsonException ex)
            {
                throw new ExternalServiceException($"Deezer {endpoint} returned something that isn't JSON", ex);
            }
        }

        private static T Deserialize<T>(string endpoint, string body)
        {
            try
            {
                return JsonSerializer.Deserialize<T>(body, _jsonOptions)
                    ?? throw new ExternalServiceException($"Deezer {endpoint} returned an empty response");
            }
            catch (JsonException ex)
            {
                throw new ExternalServiceException($"Deezer {endpoint} returned something that isn't the expected JSON", ex);
            }
        }

        /// <summary>Deezer is optional, so its setting may not be in the table at all</summary>
        private string? GetBaseUrl()
        {
            try
            {
                return environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.DeezerUrl);
            }
            catch (KeyNotFoundException)
            {
                return null;
            }
        }
    }
}
