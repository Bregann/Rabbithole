using Rabbithole.Domain.DTOs.ITunes;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Rabbithole.Domain.Interfaces.Helpers.Settings;
using Serilog;
using System.Text.Json;

namespace Rabbithole.Domain.Helpers.Podcasts
{
    /// <summary>
    /// Apple's podcast directory, which lists nearly every public podcast and needs no key. Does nothing until the
    /// PodcastSearchUrl environmental setting is added, because each search sends what was typed to it
    /// </summary>
    public class ITunesPodcastSearchClient(HttpClient httpClient, IEnvironmentalSettingHelper environmentalSettingHelper) : IPodcastSearchClient
    {
        private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

        public bool IsEnabled => !string.IsNullOrWhiteSpace(GetBaseUrl());

        public async Task<ITunesPodcast[]?> Search(string term, int limit)
        {
            var baseUrl = GetBaseUrl();

            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                return null;
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl.TrimEnd('/')}/search?media=podcast&entity=podcast&limit={limit}&term={Uri.EscapeDataString(term)}");
            HttpResponseMessage response;

            try
            {
                response = await httpClient.SendAsync(request);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                Log.Error(ex, "[Podcasts] Could not reach the podcast directory");
                throw new ExternalServiceException("Could not reach the podcast directory", ex);
            }

            using (response)
            {
                if (!response.IsSuccessStatusCode)
                {
                    Log.Warning($"[Podcasts] Search returned HTTP {(int)response.StatusCode}");
                    throw new ExternalServiceException($"The podcast directory returned HTTP {(int)response.StatusCode}");
                }

                var body = await response.Content.ReadAsStringAsync();

                try
                {
                    return JsonSerializer.Deserialize<ITunesSearchResponse>(body, _jsonOptions)?.Results
                        ?? throw new ExternalServiceException("The podcast directory returned an empty response");
                }
                catch (JsonException ex)
                {
                    throw new ExternalServiceException("The podcast directory returned something that isn't a search result", ex);
                }
            }
        }

        /// <summary>Search is optional, so its setting may not be in the table at all</summary>
        private string? GetBaseUrl()
        {
            try
            {
                return environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.PodcastSearchUrl);
            }
            catch (KeyNotFoundException)
            {
                return null;
            }
        }
    }
}
