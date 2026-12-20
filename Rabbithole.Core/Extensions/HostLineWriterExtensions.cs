using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Anthropic;
using Rabbithole.Domain.Helpers.Gemini;
using Rabbithole.Domain.Interfaces.Helpers.Stations;

#if DEBUG
using Rabbithole.Domain.MockStationHost;
#endif

namespace Rabbithole.Core.Extensions
{
    /// <summary>
    /// The station host's line writer is Claude or Gemini, whichever the StationHostWriter setting names. Settings load after
    /// the container is built, so the choice is made each time the writer is resolved. In DEBUG, a writer with no API key is
    /// swapped for the mock, so stations run without keys
    /// </summary>
    public static class HostLineWriterExtensions
    {
        public static IServiceCollection AddHostLineWriter(this IServiceCollection services)
        {
#if DEBUG
            services.AddSingleton<MockHostLineWriter>();
#endif

            return services.AddScoped<IHostLineWriter>(sp =>
            {
                var settings = sp.GetRequiredService<IStationHostSettingsHelper>();
                var gemini = settings.GetWriter() == HostLineWriterKind.Gemini;

#if DEBUG
                var key = settings.GetOptionalSetting(gemini ? EnvironmentalSettingEnum.GeminiApiKey : EnvironmentalSettingEnum.AnthropicApiKey);

                if (key.Length == 0)
                {
                    return sp.GetRequiredService<MockHostLineWriter>();
                }
#endif

                return gemini ? sp.GetRequiredService<GeminiHostLineWriter>() : sp.GetRequiredService<ClaudeHostLineWriter>();
            });
        }
    }
}
