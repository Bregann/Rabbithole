using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.MockAudiobooks;

namespace Rabbithole.Domain.Helpers.Startup
{
    /// <summary>
    /// Debug only seed data. Users aren't seeded: signing in with a Navidrome account creates them.
    /// </summary>
    public class DatabaseSeedHelper
    {
        public static async Task SeedDatabase(AppDbContext context)
        {
            await context.EnvironmentalSettings.AddAsync(new EnvironmentalSetting
            {
                Key = EnvironmentalSettingEnum.HangfireUsername.ToString(),
                Value = "admin"
            });

            await context.EnvironmentalSettings.AddAsync(new EnvironmentalSetting
            {
                Key = EnvironmentalSettingEnum.HangfirePassword.ToString(),
                Value = "password"
            });

            // Set AUDIOBOOKS_PATH to use a real audiobooks folder; otherwise (or left empty in .env) a small generated one is
            // written to the temp folder
            var audiobooksPath = Environment.GetEnvironmentVariable("AUDIOBOOKS_PATH");
            await context.EnvironmentalSettings.AddAsync(new EnvironmentalSetting
            {
                Key = EnvironmentalSettingEnum.AudiobooksPath.ToString(),
                Value = string.IsNullOrWhiteSpace(audiobooksPath) ? MockAudiobookLibrary.Create() : audiobooksPath
            });

            // Set NAVIDROME_URL before starting the API to use a real Navidrome locally
            await context.EnvironmentalSettings.AddAsync(new EnvironmentalSetting
            {
                Key = EnvironmentalSettingEnum.NavidromeUrl.ToString(),
                Value = Environment.GetEnvironmentVariable("NAVIDROME_URL") ?? ""
            });

            // LRCLIB for lyrics Navidrome doesn't have. Set LRCLIB_URL to "" to only use Navidrome's
            await context.EnvironmentalSettings.AddAsync(new EnvironmentalSetting
            {
                Key = EnvironmentalSettingEnum.LrclibUrl.ToString(),
                Value = Environment.GetEnvironmentVariable("LRCLIB_URL") ?? "https://lrclib.net"
            });

            // Set AUDIOMUSE_URL (and AUDIOMUSE_API_TOKEN if its authentication is on) to use a real AudioMuse for radio
            await context.EnvironmentalSettings.AddAsync(new EnvironmentalSetting
            {
                Key = EnvironmentalSettingEnum.AudioMuseUrl.ToString(),
                Value = Environment.GetEnvironmentVariable("AUDIOMUSE_URL") ?? ""
            });

            await context.EnvironmentalSettings.AddAsync(new EnvironmentalSetting
            {
                Key = EnvironmentalSettingEnum.AudioMuseApiToken.ToString(),
                Value = Environment.GetEnvironmentVariable("AUDIOMUSE_API_TOKEN") ?? ""
            });

            // Set LIDARR_URL and LIDARR_API_KEY to request from a real Lidarr; without them the mock Lidarr is used.
            // The profiles and root folder are left empty so Lidarr's first ones are used
            await AddSetting(context, EnvironmentalSettingEnum.LidarrUrl, Environment.GetEnvironmentVariable("LIDARR_URL") ?? "");
            await AddSetting(context, EnvironmentalSettingEnum.LidarrApiKey, Environment.GetEnvironmentVariable("LIDARR_API_KEY") ?? "");
            await AddSetting(context, EnvironmentalSettingEnum.LidarrQualityProfileId, "");
            await AddSetting(context, EnvironmentalSettingEnum.LidarrMetadataProfileId, "");
            await AddSetting(context, EnvironmentalSettingEnum.LidarrRootFolderPath, "");
            await AddSetting(context, EnvironmentalSettingEnum.LidarrWeeklyRequestLimit, "");

            // Set SLSKD_URL and SLSKD_API_KEY to show a real slskd's Soulseek connection; without them the mock flaps
            await AddSetting(context, EnvironmentalSettingEnum.SlskdUrl, Environment.GetEnvironmentVariable("SLSKD_URL") ?? "");
            await AddSetting(context, EnvironmentalSettingEnum.SlskdApiKey, Environment.GetEnvironmentVariable("SLSKD_API_KEY") ?? "");

            // Set YOUTUBE_DOWNLOAD_PATH to a folder to download with a real yt-dlp (it must be installed); without it the mock is used
            await AddSetting(context, EnvironmentalSettingEnum.YouTubeDownloadPath, Environment.GetEnvironmentVariable("YOUTUBE_DOWNLOAD_PATH") ?? "");

            // Set DEEZER_URL to https://api.deezer.com to use the real Deezer for the graph; without it the mock is used
            await AddSetting(context, EnvironmentalSettingEnum.DeezerUrl, Environment.GetEnvironmentVariable("DEEZER_URL") ?? "");

            // Set PODCAST_SEARCH_URL to https://itunes.apple.com to search Apple's podcast directory with a real Navidrome;
            // without it podcasts are added by their feed link (the mock library always has the mock search)
            await AddSetting(context, EnvironmentalSettingEnum.PodcastSearchUrl, Environment.GetEnvironmentVariable("PODCAST_SEARCH_URL") ?? "");

            // Set DISCORD_CLIENT_ID to a Discord application's id to try the desktop app's Discord setting
            await AddSetting(context, EnvironmentalSettingEnum.DiscordClientId, Environment.GetEnvironmentVariable("DISCORD_CLIENT_ID") ?? "");

            // The station host. With no API keys the mock writer and voice stand in; set ELEVENLABS_VOICE_ID to "" to play
            // stations without a host. STATION_HOST_WRITER picks Claude (ANTHROPIC_API_KEY) or Gemini (GEMINI_API_KEY)
            await AddSetting(context, EnvironmentalSettingEnum.ElevenLabsVoiceId, Environment.GetEnvironmentVariable("ELEVENLABS_VOICE_ID") ?? "mock-voice");
            await AddSetting(context, EnvironmentalSettingEnum.ElevenLabsApiKey, Environment.GetEnvironmentVariable("ELEVENLABS_API_KEY") ?? "");
            await AddSetting(context, EnvironmentalSettingEnum.ElevenLabsModelId, Environment.GetEnvironmentVariable("ELEVENLABS_MODEL_ID") ?? "");
            await AddSetting(context, EnvironmentalSettingEnum.StationHostWriter, Environment.GetEnvironmentVariable("STATION_HOST_WRITER") ?? "Claude");
            await AddSetting(context, EnvironmentalSettingEnum.StationHostName, Environment.GetEnvironmentVariable("STATION_HOST_NAME") ?? "");
            await AddSetting(context, EnvironmentalSettingEnum.AnthropicApiKey, Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY") ?? "");
            await AddSetting(context, EnvironmentalSettingEnum.GeminiApiKey, Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? "");
            await AddSetting(context, EnvironmentalSettingEnum.GeminiModel, Environment.GetEnvironmentVariable("GEMINI_MODEL") ?? "");

            // The Expo web dev server
            await context.EnvironmentalSettings.AddAsync(new EnvironmentalSetting
            {
                Key = EnvironmentalSettingEnum.WebAppUrl.ToString(),
                Value = "http://localhost:8081"
            });

            await context.SaveChangesAsync();
        }

        private static async Task AddSetting(AppDbContext context, EnvironmentalSettingEnum key, string value)
        {
            await context.EnvironmentalSettings.AddAsync(new EnvironmentalSetting { Key = key.ToString(), Value = value });
        }
    }
}
