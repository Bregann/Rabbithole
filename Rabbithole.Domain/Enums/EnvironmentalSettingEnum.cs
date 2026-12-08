namespace Rabbithole.Domain.Enums
{
    public enum EnvironmentalSettingEnum
    {
        // The audiobooks folder as the rabbitholeapi container sees it, e.g. /audiobooks (mount it read-only). One folder per book,
        // e.g. /audiobooks/Author/Title/*.m4b. Leave it out to hide audiobooks
        AudiobooksPath,

        // AudioMuse-AI, which finds songs that sound alike for radio, e.g. http://192.168.1.100:8000. Optional: without it
        // radio uses Navidrome's similar songs
        AudioMuseUrl,

        // AudioMuse's API_TOKEN, when its authentication is on
        AudioMuseApiToken,

        HangfireUsername,
        HangfirePassword,

        // LRCLIB, where lyrics come from when Navidrome has none, e.g. https://lrclib.net. Leave it out to only use Navidrome's
        // lyrics: looking a song up sends its title, artist and album to LRCLIB
        LrclibUrl,

        // Navidrome server everyone signs in with and streams from, e.g. http://192.168.1.100:4533
        NavidromeUrl,

        // Where podcast search goes, e.g. https://itunes.apple.com (Apple's free podcast directory). Leave it out to add podcasts
        // by their feed link only: searching sends what's typed to that directory
        PodcastSearchUrl,

        // Key for reporting to Project Monitor (copy it from its Manage projects page)
        ProjectMonitorApiKey,

        // The web app's address, the only browser origin allowed to call the API (with cookies), e.g. https://rabbithole.bregan.me.
        // Several are comma separated
        WebAppUrl
    }
}
