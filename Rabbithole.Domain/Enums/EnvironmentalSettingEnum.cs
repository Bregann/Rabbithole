namespace Rabbithole.Domain.Enums
{
    public enum EnvironmentalSettingEnum
    {
        // AudioMuse-AI, which finds songs that sound alike for radio, e.g. http://192.168.1.100:8000. Optional: without it
        // radio uses Navidrome's similar songs
        AudioMuseUrl,

        // AudioMuse's API_TOKEN, when its authentication is on
        AudioMuseApiToken,

        HangfireUsername,
        HangfirePassword,

        // Navidrome server everyone signs in with and streams from, e.g. http://192.168.1.100:4533
        NavidromeUrl,

        // Key for reporting to Project Monitor (copy it from its Manage projects page)
        ProjectMonitorApiKey,

        // The web app's address, the only browser origin allowed to call the API (with cookies), e.g. https://rabbithole.bregan.me.
        // Several are comma separated
        WebAppUrl
    }
}
