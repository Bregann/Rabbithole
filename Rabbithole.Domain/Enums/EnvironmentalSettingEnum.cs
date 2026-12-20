namespace Rabbithole.Domain.Enums
{
    public enum EnvironmentalSettingEnum
    {
        // The audiobooks folder as the rabbitholeapi container sees it, e.g. /audiobooks (mount it read-only). One folder per book,
        // e.g. /audiobooks/Author/Title/*.m4b. Leave it out to hide audiobooks
        AudiobooksPath,

        // An Anthropic API key, for the station host's lines when StationHostWriter is Claude (the default). Writing a line sends
        // the song's artist, the station's name and the time of day to Anthropic
        AnthropicApiKey,

        // AudioMuse-AI, which finds songs that sound alike for radio, e.g. http://192.168.1.100:8000. Optional: without it
        // radio uses Navidrome's similar songs
        AudioMuseUrl,

        // AudioMuse's API_TOKEN, when its authentication is on
        AudioMuseApiToken,

        // Deezer's public API, for the artist graph, related artists and 30-second previews, e.g. https://api.deezer.com.
        // Optional: leave it out to hide the graph, as looking an artist up sends their name to Deezer
        DeezerUrl,
        // The Discord application the desktop app shows what's playing as (its Application ID, from the Discord developer
        // portal). Optional: without it the desktop app's Discord setting stays off
        DiscordClientId,

        // An ElevenLabs API key, for the station host's voice. Each line's text is sent to ElevenLabs once, then the audio is kept
        ElevenLabsApiKey,

        // The ElevenLabs model the host speaks with. Optional: eleven_flash_v2_5 (half the credits) when left out;
        // eleven_v3 and the eleven_v4 models (eleven_v4_turbo too) are more expressive and let the host [laugh]
        ElevenLabsModelId,

        // The ElevenLabs voice the station host speaks with (its voice id). Stations play without a host until it's set
        ElevenLabsVoiceId,

        // A Google Gemini API key, for the station host's lines when StationHostWriter is Gemini
        GeminiApiKey,

        // The Gemini model that writes the host's lines. Optional: gemini-flash-latest when left out
        GeminiModel,

        HangfireUsername,
        HangfirePassword,

        // Lidarr, which fetches the artists and albums people request, e.g. http://192.168.1.100:8686. Optional: without it
        // requests are hidden
        LidarrUrl,

        // Lidarr's API key (Settings > General)
        LidarrApiKey,

        // Lidarr's quality profile id for requested artists. Optional: the root folder's default, else Lidarr's first profile
        LidarrQualityProfileId,

        // Lidarr's metadata profile id for requested artists. Optional: the root folder's default, else Lidarr's first profile
        LidarrMetadataProfileId,

        // Where Lidarr puts requested artists, e.g. /music. Optional: Lidarr's first root folder
        LidarrRootFolderPath,

        // How many requests each person can make in any seven days. Optional: no limit when left out, empty or 0
        LidarrWeeklyRequestLimit,

        // LRCLIB, where lyrics come from when Navidrome has none, e.g. https://lrclib.net. Leave it out to only use Navidrome's
        // lyrics: looking a song up sends its title, artist and album to LRCLIB
        LrclibUrl,

        // Navidrome server everyone signs in with and streams from, e.g. http://192.168.1.100:4533
        NavidromeUrl,

        // slskd, the Soulseek client Lidarr downloads through (e.g. with Tubifarry), e.g. http://192.168.1.100:5030.
        // Optional: without it Rabbithole can't show whether Soulseek is connected
        SlskdUrl,

        // An slskd API key. Any key shows the status; reconnecting needs slskd's primary key (SLSKD_API_KEY on its container)
        SlskdApiKey,
        // Where podcast search goes, e.g. https://itunes.apple.com (Apple's free podcast directory). Leave it out to add podcasts
        // by their feed link only: searching sends what's typed to that directory
        PodcastSearchUrl,

        // Key for reporting to Project Monitor (copy it from its Manage projects page)
        ProjectMonitorApiKey,

        // The web app's address, the only browser origin allowed to call the API (with cookies), e.g. https://rabbithole.bregan.me.
        // Several are comma separated
        WebAppUrl,

        // Where YouTube downloads are saved inside the API container, e.g. /youtube: mount the folder Navidrome reads them
        // from there (the one MeTube used). Optional: without it YouTube downloads are hidden
        YouTubeDownloadPath,

        // The station host's name, which the host introduces themself as. Optional: Dougie Burrows when left out
        StationHostName,

        // Who writes the station host's lines: Claude (Claude Haiku, the default) or Gemini
        StationHostWriter
    }
}
