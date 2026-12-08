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

            // Set AUDIOBOOKS_PATH to use a real audiobooks folder; otherwise a small generated one is written to the temp folder
            await context.EnvironmentalSettings.AddAsync(new EnvironmentalSetting
            {
                Key = EnvironmentalSettingEnum.AudiobooksPath.ToString(),
                Value = Environment.GetEnvironmentVariable("AUDIOBOOKS_PATH") ?? MockAudiobookLibrary.Create()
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

            // The Expo web dev server
            await context.EnvironmentalSettings.AddAsync(new EnvironmentalSetting
            {
                Key = EnvironmentalSettingEnum.WebAppUrl.ToString(),
                Value = "http://localhost:8081"
            });

            await context.SaveChangesAsync();
        }
    }
}
