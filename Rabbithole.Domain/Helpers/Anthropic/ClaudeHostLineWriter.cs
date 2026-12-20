using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Stations;
using Serilog;

namespace Rabbithole.Domain.Helpers.Anthropic
{
    /// <summary>
    /// Claude Haiku writes the station host's lines: short, cheap and quick. Needs the AnthropicApiKey setting. Effort is low,
    /// as a one-line joke doesn't need much thought
    /// </summary>
    public class ClaudeHostLineWriter(HttpClient httpClient, IStationHostSettingsHelper settingsHelper) : IHostLineWriter
    {
        private const string Model = "claude-haiku-5-5";

        public async Task<string?> WriteLine(HostLinePrompt prompt)
        {
            var apiKey = settingsHelper.GetOptionalSetting(EnvironmentalSettingEnum.AnthropicApiKey);

            if (apiKey.Length == 0)
            {
                throw new ExternalServiceException("The AnthropicApiKey setting is missing, so Claude can't write the host's lines");
            }

            var client = new AnthropicClient
            {
                HttpClient = httpClient,
                ApiKey = apiKey,
                MaxRetries = 1
            };

            Message message;

            try
            {
                message = await client.Messages.Create(new MessageCreateParams
                {
                    Model = Model,
                    MaxTokens = 1024,
                    System = prompt.SystemPrompt,
                    OutputConfig = new OutputConfig { Effort = Effort.Low },
                    Messages = [new UserMessageParam { Content = prompt.UserPrompt }]
                });
            }
            catch (AnthropicException ex)
            {
                Log.Error(ex, "[Stations] Claude couldn't write a line");
                throw new ExternalServiceException("Claude couldn't write the host's line", ex);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                // A timeout or dropped connection the SDK doesn't wrap
                Log.Error(ex, "[Stations] Could not reach Claude");
                throw new ExternalServiceException("Could not reach Claude", ex);
            }

            if (message.StopReason == "refusal")
            {
                Log.Warning("[Stations] Claude declined to write a line");
                return null;
            }

            var text = string.Concat(message.Content.Select(x => x.Value).OfType<TextBlock>().Select(x => x.Text));
            return text.Length == 0 ? null : text;
        }
    }
}
