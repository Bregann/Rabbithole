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
`rabbithole.bregan.me`, on Android, and in a desktop app. Navidrome stays the music server; Rabbithole is the player.

The product plan is in [`docs/BRIEF.md`](docs/BRIEF.md); project structure and coding conventions are in [`CLAUDE.md`](CLAUDE.md).

## Screenshots

![Home on desktop](docs/screenshots/desktop-home.png)

| Album, with the queue | Now playing |
|---|---|
| ![Album on desktop](docs/screenshots/desktop-album.png) | ![Now playing on desktop](docs/screenshots/desktop-now-playing.png) |
| **Search** | **Light theme, Teal accent** |
| ![Search on desktop](docs/screenshots/desktop-search.png) | ![Light theme on desktop](docs/screenshots/desktop-light-teal.png) |

<p align="center">
  <img src="docs/screenshots/phone-home.png" alt="Home on a phone" width="240" />
  <img src="docs/screenshots/phone-album.png" alt="Album on a phone" width="240" />
  <img src="docs/screenshots/phone-now-playing.png" alt="Now playing on a phone" width="240" />
</p>

## What it does (v1)

- **Sign in with Navidrome.** No separate accounts; the first person to sign in is the admin.
- **Home:** recently played (albums and playlists), recently added, on repeat, and shuffle the library or your liked songs.
- **Library:** albums, artists, playlists and liked songs, with search across all of them.
- **Playlists:** create, rename, delete, add songs, remove songs and reorder, saved straight to Navidrome.
- **Player:** queue with shuffle and repeat, play next / add to queue, seeking, media keys and lock-screen controls.
  The queue is saved to Navidrome, so it follows you between devices.
- **Caching:** the next few songs are downloaded ahead so playback doesn't stall; the queue shows which are cached.
- **Scrobbling:** plays go to Navidrome, which forwards them to ListenBrainz if you've set that up.
- **Settings:** five themes (Dark, Light, Midnight, OLED, Slate), six accents, stream quality and how many songs to cache ahead.

Discovery (Deezer, ListenBrainz, Lidarr, AudioMuse) and podcasts come after v1.

## Running it

Rabbithole ships as **two Docker images**, `rabbitholeapi` (the API) and `rabbitholeweb` (the web app), and needs a Postgres
database. It's created and migrated on first start. Put the API at `rabbitholeapi.bregan.me` (with `proxy_buffering off;`) and the
web app at `rabbithole.bregan.me`.

- **Unraid:** use `unraid/rabbitholeapi.xml` and `unraid/rabbitholeweb.xml`.
- **Docker Compose:** see `docker-compose.example.yml`.

Only the bootstrap values are environment variables:

| Variable | What it's for |
|---|---|
| `RabbitholeConnString` | Postgres connection string |
| `JwtKey` | Random string, 32+ characters. Changing it signs everyone out |
| `JwtValidIssuer` | e.g. `https://rabbithole.bregan.me` |
| `JwtValidAudience` | e.g. `rabbithole` |

Everything else is a row in the `EnvironmentalSettings` table (`Key`, `Value`). Add these before the first start:

| Key | What it's for |
|---|---|
| `NavidromeUrl` | Navidrome server everyone signs in with and streams from |
| `HangfireUsername`, `HangfirePassword` | Job dashboard at `/hangfire` |
| `ProjectMonitorApiKey` | Optional: heartbeat to Project Monitor |
| `WebAppUrl` | The web app's address, e.g. `https://rabbithole.bregan.me`: the only site allowed to call the API with cookies (CORS) |

Put Nginx Proxy Manager in front with `proxy_buffering off;` so seeking works.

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

In development the settings table is seeded on every start. Set `NAVIDROME_URL` in your shell before starting the API to use a
real Navidrome. Without it, the API serves a **mock library** instead (a few albums, artists and playlists with generated covers
and short audio clips), so the app runs with no server at all. Sign in with any username and password.

To try the production web build against the API, export it into the API's `wwwroot` (ignored by git):

```bash
cd rabbithole.app && npx expo export -p web && rm -rf ../Rabbithole.Core/wwwroot && cp -r dist ../Rabbithole.Core/wwwroot
```

Playback uses `expo-audio` on the web and Android. Background playback and the lock-screen controls on Android need a development build.

EF Core migrations are created with:

```bash
dotnet ef migrations add <Name> --project Rabbithole.Domain --startup-project Rabbithole.Core --output-dir Database/Migrations
```
