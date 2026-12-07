namespace Rabbithole.Domain.Enums
{
    public enum EnvironmentalSettingEnum
    {
        HangfireUsername,
        HangfirePassword,

        // LRCLIB, where lyrics come from when Navidrome has none, e.g. https://lrclib.net. Leave it out to only use Navidrome's
        // lyrics: looking a song up sends its title, artist and album to LRCLIB
        LrclibUrl,

        // Navidrome server everyone signs in with and streams from, e.g. http://192.168.1.100:4533
        NavidromeUrl,

        // Key for reporting to Project Monitor (copy it from its Manage projects page)
        ProjectMonitorApiKey,

        // The web app's address, the only browser origin allowed to call the API (with cookies), e.g. https://rabbithole.bregan.me.
        // Several are comma separated
        WebAppUrl
    }
}
