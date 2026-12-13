using Rabbithole.Domain.DTOs.Slskd;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Settings;
using Rabbithole.Domain.Interfaces.Helpers.Slskd;
using Serilog;
using System.Net;
using System.Text.Json;

namespace Rabbithole.Domain.Helpers.Slskd
{
    /// <summary>
    /// slskd's API. Does nothing until the SlskdUrl and SlskdApiKey settings are added. Any key can read the state, but
    /// connecting needs slskd's primary key (SLSKD_API_KEY, an administrator key); the read-only keys in slskd.yml get 403.
    /// </summary>
    public class SlskdClient(HttpClient httpClient, IEnvironmentalSettingHelper environmentalSettingHelper) : ISlskdClient
    {
        private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(GetSetting(EnvironmentalSettingEnum.SlskdUrl))
            && !string.IsNullOrWhiteSpace(GetSetting(EnvironmentalSettingEnum.SlskdApiKey));

        public async Task<SlskdServerState> GetServerState()
        {
            // The status is polled while it's on screen, so a failure is only thrown: the caller logs it once
            var (status, body) = await Exchange("application", HttpMethod.Get);

            if (status != HttpStatusCode.OK)
            {
                throw new ExternalServiceException($"slskd application returned HTTP {(int)status}");
            }

            try
            {
                return JsonSerializer.Deserialize<SlskdApplicationState>(body, _jsonOptions)?.Server
                    ?? throw new ExternalServiceException("slskd application returned no server state");
            }
            catch (JsonException ex)
            {
                throw new ExternalServiceException("slskd application returned something that isn't its state", ex);
            }
        }

        public async Task<bool> Connect()
        {
            var (status, body) = await Exchange("server", HttpMethod.Put);

            if (status == HttpStatusCode.Forbidden)
            {
                Log.Warning("[Slskd] The API key can't reconnect slskd: it needs slskd's primary key (SLSKD_API_KEY)");
                return false;
            }

            // 205 means slskd was already trying and has started again
            if ((int)status is >= 200 and < 300)
            {
                return true;
            }

            Log.Warning($"[Slskd] connect returned HTTP {(int)status}: {body}");
            throw new ExternalServiceException($"slskd connect returned HTTP {(int)status}");
        }

        private async Task<(HttpStatusCode Status, string Body)> Exchange(string endpoint, HttpMethod method)
        {
            var baseUrl = GetSetting(EnvironmentalSettingEnum.SlskdUrl);

            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new InvalidOperationException("slskd isn't set up: add the SlskdUrl and SlskdApiKey settings");
            }

            using var request = new HttpRequestMessage(method, $"{baseUrl.TrimEnd('/')}/api/v0/{endpoint}");
            request.Headers.Add("X-API-Key", GetSetting(EnvironmentalSettingEnum.SlskdApiKey) ?? "");

            if (method == HttpMethod.Put)
            {
                // slskd's controller only accepts JSON
                request.Content = new StringContent("", System.Text.Encoding.UTF8, "application/json");
            }

            try
            {
                using var response = await httpClient.SendAsync(request);
                return (response.StatusCode, await response.Content.ReadAsStringAsync());
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                Log.Error(ex, $"[Slskd] {endpoint} could not reach slskd");
                throw new ExternalServiceException($"Could not reach slskd ({endpoint})", ex);
            }
        }

        /// <summary>slskd is optional, so its settings may not be in the table at all</summary>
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
