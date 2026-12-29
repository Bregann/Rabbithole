<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/images/banner-dark.png" />
    <source media="(prefers-color-scheme: light)" srcset="docs/images/banner-light.png" />
    <img src="docs/images/banner-red.png" alt="Rabbithole" width="380" />
  </picture>
</p>

<p align="center">
  A self-hosted music player for the household, on the web, Android and desktop.
</p>

Everyone signs in with their own **Navidrome** account and plays their own library and playlists, on the web at
`rabbithole.bregan.me`, on Android, and in a desktop app. Navidrome stays the music server; Rabbithole is the player, plus
discovery, requests, podcasts, audiobooks and a yearly wrap-up around it.

The product plan is in [`docs/BRIEF.md`](docs/BRIEF.md); project structure and coding conventions are in [`CLAUDE.md`](CLAUDE.md).

![Home on desktop](docs/screenshots/desktop-home.png)

<p align="center">
  <img src="docs/screenshots/phone-home.png" alt="Home on a phone" width="200" />
  <img src="docs/screenshots/phone-album.png" alt="Album on a phone" width="200" />
  <img src="docs/screenshots/phone-now-playing.png" alt="Now playing on a phone" width="200" />
  <img src="docs/screenshots/phone-lyrics.png" alt="Synced lyrics on a phone" width="200" />
</p>

## Features

### Listening

- **Sign in with Navidrome.** No separate accounts; the first person to sign in is the admin.
- **Home:** your year so far, recently played, recently added, on repeat, and shuffle the library or your liked songs.
- **Library:** playlists, albums, artists, songs, genres, release years and decades, with search across all of them.
- **Playlists:** create, rename, delete, add, remove and reorder, saved straight to Navidrome. "Songs that fit this playlist"
  suggests more from your library.
- **Player:** queue with shuffle and repeat, play next / add to queue, seeking, media keys and lock-screen controls.
  The queue is kept on the device, so it's still there after closing the app, and in Navidrome, so it follows you between devices.
- **Even volume:** quiet songs come up and loud ones come down, so you don't reach for the volume between songs. Off, Quiet, Normal
  or Loud on each device, and in the car. Songs without ReplayGain tags are measured by the server in the background.
- **Synced lyrics** on now playing, from Navidrome or LRCLIB, that follow the song.
- **Radio** from any song, album or artist: songs that sound alike from your own library (AudioMuse, else Navidrome).
- **Radio stations:** tune in to Rabbithole Radio (the whole library), a decade, a genre or a playlist, with a silly host between
  the songs every 3 to 5 songs (lines by Claude or Gemini, read by an ElevenLabs voice, recorded once and reused). The host
  stops before your ElevenLabs plan's characters run out, so it never bills past them.
- **Not for me:** hide songs and artists from radio, library shuffle and Made for you.
- **Caching and downloads:** the next few songs are cached so playback doesn't stall, and albums, playlists and liked songs
  can be downloaded to play with no connection, as can audiobooks and podcast episodes (a place reached offline is sent
  once the server can be reached again).
- **Casting** to Chromecast, Sonos and DLNA/UPnP speakers, and **remote control** of your other signed-in devices.
- **Android Auto**, with its own player so the car browses and plays with the app closed.
- **Discord Rich Presence** in the desktop app.
- **Scrobbling:** plays go to Navidrome, which forwards them to ListenBrainz if you've set that up.
- **Settings:** five themes (Dark, Light, Midnight, OLED, Slate), six accents, stream and download quality, and how many
  songs to cache ahead.

| Album, with the queue | Synced lyrics |
|---|---|
| ![Album on desktop](docs/screenshots/desktop-album.png) | ![Lyrics on desktop](docs/screenshots/desktop-lyrics.png) |
| **Search** | **Browse by genre** |
| ![Search on desktop](docs/screenshots/desktop-search.png) | ![A genre on desktop](docs/screenshots/desktop-genre.png) |

### Finding new music

- **Discover:** ListenBrainz's made-for-you playlists (matched to your library) and your top artists this month.
- **Artist graph:** related artists from Deezer, with 30-second previews of the ones you don't have.
- **Requests:** request albums and artists through Lidarr (with an optional weekly limit), choose a release yourself,
  and see whether Soulseek (slskd) is connected.
- **YouTube downloads:** paste a YouTube or YouTube Music link and it's saved as audio into a folder Navidrome reads,
  and shows up in Recently added.

| Discover | Artist graph |
|---|---|
| ![Discover on desktop](docs/screenshots/desktop-discover.png) | ![Artist graph on desktop](docs/screenshots/desktop-graph.png) |
| **Requests and YouTube downloads** | **Settings** |
| ![Requests on desktop](docs/screenshots/desktop-requests.png) | ![Settings on desktop](docs/screenshots/desktop-settings.png) |

### Podcasts, audiobooks and your year

- **Podcasts:** follow by directory search or feed link. Feeds refresh hourly, each person's place in each episode is saved,
  and episodes play in the same queue as songs, with any speed from 0.5× to 2× (presets, 0.05 steps or typed in) and 15 s back / 30 s forward.
- **Audiobooks** from a folder mounted into the API: chapters from tags or files, each person's place saved, and uploads
  from the app.
- **Wrap-up:** your year in Rabbithole (minutes listened, top songs, artists and albums, earlier listens imported from
  ListenBrainz), saved as a playlist and drawn as an image to share.

| Podcasts | An audiobook |
|---|---|
| ![Podcasts on desktop](docs/screenshots/desktop-podcasts.png) | ![An audiobook on desktop](docs/screenshots/desktop-audiobook.png) |

![Wrap-up on desktop](docs/screenshots/desktop-wrap-up.png)

<p align="center">
  <img src="docs/screenshots/phone-discover.png" alt="Discover on a phone" width="200" />
  <img src="docs/screenshots/phone-wrap-up.png" alt="Wrap-up on a phone" width="200" />
  <img src="docs/screenshots/phone-podcast-list.png" alt="Podcasts on a phone" width="200" />
  <img src="docs/screenshots/phone-audiobooks.png" alt="Audiobooks on a phone" width="200" />
</p>

## Running it

Rabbithole ships as **two Docker images**, `rabbitholeapi` (the API) and `rabbitholeweb` (the web app), and needs a Postgres
database. It's created and migrated on first start. Put the API at `rabbitholeapi.bregan.me` (with `proxy_buffering off;` and
websockets on) and the web app at `rabbithole.bregan.me`.

- **Unraid:** use `unraid/rabbitholeapi.xml` and `unraid/rabbitholeweb.xml`.
- **Docker Compose:** see `docker-compose.example.yml`.
- **Android:** released to Google Play from `release-android.yml`.
- **Desktop (Windows):** every change to `rabbithole.desktop` is released to GitHub Releases (`desktop-v<date>.<n>`), and the
  app updates itself.

Only the bootstrap values are environment variables:

| Variable | What it's for |
|---|---|
| `RabbitholeConnString` | Postgres connection string |
| `JwtKey` | Random string, 32+ characters. Changing it signs everyone out |
| `JwtValidIssuer` | e.g. `https://rabbithole.bregan.me` |
| `JwtValidAudience` | e.g. `rabbithole` |

Everything else is a row in the `EnvironmentalSettings` table (`Key`, `Value`). The first four are needed; every other
feature stays hidden until its setting is there.

| Key | What it's for |
|---|---|
| `NavidromeUrl` | Navidrome server everyone signs in with and streams from |
| `WebAppUrl` | The web app's address, e.g. `https://rabbithole.bregan.me`: the only site allowed to call the API with cookies (CORS). Several are comma separated |
| `HangfireUsername`, `HangfirePassword` | Job dashboard at `/hangfire` |
| `LrclibUrl` | Lyrics Navidrome doesn't have, e.g. `https://lrclib.net` |
| `AudioMuseUrl`, `AudioMuseApiToken` | AudioMuse-AI for radio. Without it, radio uses Navidrome's similar songs |
| `DeezerUrl` | The artist graph and previews: `https://api.deezer.com` |
| `LidarrUrl`, `LidarrApiKey` | Requests. Optional: `LidarrQualityProfileId`, `LidarrMetadataProfileId`, `LidarrRootFolderPath`, `LidarrWeeklyRequestLimit` |
| `SlskdUrl`, `SlskdApiKey` | Soulseek status on Requests. slskd's primary key also lets Reconnect work |
| `YouTubeDownloadPath` | YouTube downloads, e.g. `/youtube`: mount the folder Navidrome reads there, writable by the container's user (uid 1654). A Navidrome admin's downloads show up straight away; everyone else's when Navidrome's folder watching or next scan finds them |
| `PodcastSearchUrl` | Podcast directory search: `https://itunes.apple.com`. Without it, podcasts are added by feed link |
| `AudiobooksPath` | Audiobooks, e.g. `/audiobooks`: mount the folder there, one folder per book (`Author/Title`) |
| `DiscordClientId` | A Discord application id, for the desktop app's Rich Presence |
| `ElevenLabsVoiceId`, `ElevenLabsApiKey` | Radio stations' host: the ElevenLabs voice and key. Without a voice, stations play songs only. The key needs Text to Speech and User read access (to check the characters left, so the host stops before your plan's limit). On the free plan, use one of ElevenLabs' default voices: Voice Library voices need a paid plan through the API (HTTP 402), and the host rests an hour after one is refused. Optional: `ElevenLabsModelId` (default `eleven_flash_v2_5`; `eleven_v3` and the v4 models, such as `eleven_v4_turbo`, also get laughs and sighs) |
| `StationHostWriter` | Who writes the host's lines: `Claude` (default, needs `AnthropicApiKey`) or `Gemini` (needs `GeminiApiKey`, optional `GeminiModel`). Optional: `StationHostName` (default Dougie Burrows) |
| `ProjectMonitorApiKey` | Heartbeat to Project Monitor |

Scheduled jobs (on the dashboard): podcast refresh (hourly), audiobook scan (every 6 hours), clearing unfinished audiobook
uploads (hourly), importing ListenBrainz listens (daily), measuring how loud new songs are (hourly) and updating yt-dlp (daily).

## Developing

Requires the .NET 11 SDK, Node 26 and Docker.

```bash
dotnet run --project Rabbithole.Core    # API on :5070 with a throwaway Postgres container, seeded
```

```bash
cd rabbithole.app && npx expo start     # web and Android
```

```bash
dotnet test                             # integration tests against a throwaway Postgres container
```

In development the settings table is seeded on every start from a local `.env` file (copy `.env.example`; it lists every
variable). Anything left empty uses a **mock** instead: with an empty file the whole app runs with no servers at all. The mock
Navidrome serves a few albums, artists and playlists with generated covers and short audio clips (sign in with any username
and password), and Lidarr, slskd, Deezer, ListenBrainz, AudioMuse, LRCLIB, yt-dlp and the podcast directory each have one too.
Audiobooks come from a small generated folder.

Playback uses `expo-audio` on the web and Android. Background playback and the lock-screen controls on Android need a development build.

EF Core migrations are created with:

```bash
dotnet ef migrations add <Name> --project Rabbithole.Domain --startup-project Rabbithole.Core --output-dir Database/Migrations
```
