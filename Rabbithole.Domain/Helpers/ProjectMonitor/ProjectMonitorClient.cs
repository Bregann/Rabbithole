using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.ProjectMonitor;
using Rabbithole.Domain.Interfaces.Helpers.Settings;
using Serilog;
using System.Net.Http.Json;

namespace Rabbithole.Domain.Helpers.ProjectMonitor
{
    /// <summary>
    /// Reports to Project Monitor (POST /api/report) so its Heartbeat check knows this project is running.
    /// Does nothing until the ProjectMonitorApiKey environmental setting is added.
    /// </summary>
    public class ProjectMonitorClient(HttpClient httpClient, IEnvironmentalSettingHelper environmentalSettingHelper) : IProjectMonitorClient
    {
        // Project Monitor is reached over the internal Docker network, like CommsSender
        private const string ReportUrl = "http://ProjectMonitor:8080/api/report";

        private static bool _missingKeyLogged;

        public async Task SendHeartbeat()
        {
            string? apiKey = TryGetApiKey();

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                if (!_missingKeyLogged)
                {
                    Log.Information("[ProjectMonitor] No ProjectMonitorApiKey setting, so heartbeats are off");
                    _missingKeyLogged = true;
                }

                return;
            }

            try
            {
                using HttpRequestMessage request = new(HttpMethod.Post, ReportUrl)
                {
                    Content = JsonContent.Create(new { values = new Dictionary<string, object>() })
                };
                request.Headers.Add("X-ProjectMonitor-ApiKey", apiKey);

                using HttpResponseMessage response = await httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    Log.Warning($"[ProjectMonitor] Heartbeat rejected with {(int)response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"[ProjectMonitor] Couldn't send heartbeat: {ex.Message}");
            }
        }

        private string? TryGetApiKey()
        {
            try
            {
                return environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.ProjectMonitorApiKey);
            }
            catch (KeyNotFoundException)
            {
                return null;
            }
        }
    }
}
