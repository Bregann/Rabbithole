using Rabbithole.Domain.DTOs.Gemini;
using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Stations;
using Serilog;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rabbithole.Domain.Helpers.Gemini
{
    /// <summary>
    /// Gemini writes the station host's lines when StationHostWriter is Gemini. Needs the GeminiApiKey setting; the model is
    /// GeminiModel, else gemini-flash-latest. A blocked prompt or answer comes back as null
    /// </summary>
    public class GeminiHostLineWriter(HttpClient httpClient, IStationHostSettingsHelper settingsHelper) : IHostLineWriter
    {
        private const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models/";
        private const string DefaultModel = "gemini-flash-latest";

        private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public async Task<string?> WriteLine(HostLinePrompt prompt)
        {
            var apiKey = settingsHelper.GetOptionalSetting(EnvironmentalSettingEnum.GeminiApiKey);

            if (apiKey.Length == 0)
            {
                throw new ExternalServiceException("The GeminiApiKey setting is missing, so Gemini can't write the host's lines");
            }

            var model = settingsHelper.GetOptionalSetting(EnvironmentalSettingEnum.GeminiModel);
            var body = new GeminiGenerateContentRequest
            {
                SystemInstruction = new GeminiContent { Parts = [new GeminiPart { Text = prompt.SystemPrompt }] },
                Contents = [new GeminiContent { Role = "user", Parts = [new GeminiPart { Text = prompt.UserPrompt }] }],
                // Room for a thinking model's reasoning as well as the line
                GenerationConfig = new GeminiGenerationConfig { Temperature = 1.0, MaxOutputTokens = 2048 }
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}{Uri.EscapeDataString(model.Length > 0 ? model : DefaultModel)}:generateContent")
            {
                Content = JsonContent.Create(body, options: _jsonOptions)
            };
            request.Headers.Add("x-goog-api-key", apiKey);

            using var response = await Send(request);
            var text = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Log.Warning($"[Stations] Gemini returned HTTP {(int)response.StatusCode}");
                throw new ExternalServiceException($"Gemini returned HTTP {(int)response.StatusCode}");
            }

            GeminiGenerateContentResponse? result;

            try
            {
                result = JsonSerializer.Deserialize<GeminiGenerateContentResponse>(text, _jsonOptions);
            }
            catch (JsonException ex)
            {
                throw new ExternalServiceException("Gemini returned something that isn't a generateContent response", ex);
            }

            var candidate = result?.Candidates.FirstOrDefault();

            if (result?.PromptFeedback?.BlockReason != null || candidate?.FinishReason is "SAFETY" or "PROHIBITED_CONTENT" or "BLOCKLIST")
            {
                Log.Warning("[Stations] Gemini blocked a line");
                return null;
            }

            var line = string.Concat((candidate?.Content?.Parts ?? []).Where(x => x.Thought != true).Select(x => x.Text));
            return line.Length == 0 ? null : line;
        }

        private async Task<HttpResponseMessage> Send(HttpRequestMessage request)
        {
            try
            {
                return await httpClient.SendAsync(request);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                Log.Error(ex, "[Stations] Could not reach Gemini");
                throw new ExternalServiceException("Could not reach Gemini", ex);
            }
        }
    }
}
