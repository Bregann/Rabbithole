# Rabbithole: fresh start brief (v2)

The plan for rebuilding Rabbithole from an empty solution. It replaces the first brief and folds in
every decision made since. The old code stays on GitHub (`Bregann/Rabbithole`, `main`) for reference.

Design canvas (mockups, themes, logo): https://claude.ai/artifact/LsJfurxmckfZP9uJvWjWAs

---

## What Rabbithole is

A self-hosted music player for a household. Two Docker containers on Unraid (the API at `rabbitholeapi.bregan.me`, the web app
at `rabbithole.bregan.me`), used three ways:

- **Web** at `rabbithole.bregan.me`
- **Android app**, released through Google Play
- **Desktop app** (Electron)

Everyone signs in with their own **Navidrome** account and plays their own library and playlists.
Navidrome stays the music server; Rabbithole is a better front end for it, with discovery to come later.

---

## Decisions

| Area | Decision |
|---|---|
| Server | ASP.NET Core API in its own image (`rabbitholeapi`); the web build in another (`rabbitholeweb`, nginx). Postgres is external. |
| Hosting | Unraid, behind **Nginx Proxy Manager**: `rabbitholeapi.bregan.me` (API) and `rabbithole.bregan.me` (web), HTTPS via NPM. |
| Clients | **One Expo app** (`rabbithole.app`, Expo Router) builds both the **web** SPA and the **Android** app. |
| Desktop | **Electron** shell around the web build (`rabbithole.desktop`). |
| Mobile platforms | **Android only.** No iOS. |
| Android releases | Google Play (internal → alpha/beta → production), pipeline copied from **RetroTrack**. |
| Desktop releases | electron-builder → GitHub Releases, with `electron-updater` auto-update (the repo is public). |
| Styling | Plain React Native `StyleSheet`, no UI kit. Colours come from the active **theme**. |
| Playback | **Online first.** Start streaming immediately, cache as it plays, preload the next N songs (default 3). |
| v1 scope | **A basic working player.** No podcasts, no discovery yet. |
| Look | Own identity (not Spotify): warm black, red accent, hairlines, mono labels. See Design. |
| Logo | **Rabbit in the hole.** |

---

## v1 scope

**In**
- Sign in with Navidrome username/password (web, Android, desktop).
- Home: greeting + library stats, Shuffle library, Shuffle liked, Recently played (what you started: albums, playlists, artists, radios and songs played on their own),
  Recently added, On repeat.
- Library: playlists, albums, artists, songs; search; album, artist and playlist pages; cover art.
- Playlists: view, play, create, rename, delete, add/remove songs, reorder (saved to Navidrome under the user's account).
- Favourites (Subsonic star/unstar).
- Player: play/pause, seek, next/previous, shuffle, repeat, volume (web/desktop), queue (add next, add to end,
  reorder, clear), now playing view.
- Streaming with cache + preload of the next N songs; per-device quality and cache settings.
- Volume levelling: Off, Quiet, Normal or Loud per device, from ReplayGain tags or measured by the server.
- Scrobbling to Navidrome (which forwards to ListenBrainz).
- Lock screen, notification and headphone controls on Android; media keys on web and desktop.
- Queue and position remembered per user between sessions and across devices.
- Themes and accent colour.

**Out of v1 (later)**: pinned offline downloads, podcasts, discovery (Rabbithole graph, Deezer previews,
Lidarr requests, ListenBrainz picks, AudioMuse suggestions, "not for me"), lyrics, remote control between devices (built),
household Jam, Android Auto, yearly wrap-up.

---

## Architecture

### Repository layout

```
Rabbithole.sln
├── Rabbithole.Core/             # ASP.NET Core API host (thin): controllers, ResultExtensions, Program.cs
├── Rabbithole.Domain/           # All business logic (same layout as the CLAUDE.md conventions)
├── Rabbithole.Tests/            # NUnit + Moq + Testcontainers
├── rabbithole.app/              # Expo app: web + Android
├── rabbithole.desktop/          # Electron shell
├── Dockerfile.api               # dotnet publish → aspnet (rabbitholeapi)
├── Dockerfile.web               # expo export (web) → nginx (rabbitholeweb)
├── docker-compose.example.yml
├── unraid/rabbitholeapi.xml, rabbitholeweb.xml
└── .github/
    ├── workflows/               # ci.yml, PushToDocker.yml, release-android.yml, release-desktop.yml, expo-sdk-check.yml
    └── scripts/                 # play-next-version-code.mjs, android-release-signing.mjs (from RetroTrack)
```

### Expo app (`rabbithole.app`)

Follows `retrotrack.app`'s structure, which already carries Orbit's patterns over to Expo:

```
rabbithole.app/
├── app/                         # Expo Router: (auth)/login, (tabs)/index|search|library, album/[id], artist/[id], playlist/[id], settings
├── components/<feature>/        # small render-only components
├── components/common/           # small building blocks: Button, IconButton, Icon, Cover, Chip, SectionHeader, StateView, TextField, ...
├── components/media/            # song, album, artist and playlist rows, tiles and lists shared across features: TrackRow, TrackList, MediaTile, ...
├── components/menus/            # the song and collection action menus (right-click / long-press) and their parts
├── components/modals/           # ModalSheet and the generic modals built on it (ConfirmModal, TextInputModal)
├── context/                     # authContext, playerContext, themeContext
├── helpers/                     # apiClient.ts, QueryKeys.ts, mutations/useMutation*.ts, notificationHelper, keychainHelper
├── hooks/ui/                    # useThemedStyles, useResponsive, usePagePadding, useContextMenuProps, ...
├── hooks/player/                # song and playback actions used across screens: useToggleFavourite, useShufflePlay, useCacheStatus
├── interfaces/api/<feature>/    # mirror the C# DTOs (camelCase)
├── player/                      # audioEngine.ts (expo-audio playlist, web + Android) + the queue reducer
├── cache/                       # cacheManager.native.ts (expo-file-system) / cacheManager.web.ts (Cache Storage)
├── styles/<feature>.ts          # StyleSheet.create per feature, built from theme tokens
└── theme/                       # themes.ts (Dark, Light, Midnight, OLED, Slate), accents, tokens
```

- `web.output: "single"`, so `npx expo export -p web` produces a static SPA that ASP.NET serves with `MapFallbackToFile("index.html")`.
- Platform differences live in `.native.ts` / `.web.ts` files behind one interface; screens never branch on platform.
- Styles depend on the theme, so `styles/<feature>.ts` exports a hook that builds and memoises a `StyleSheet` from the current
  theme tokens. No hard-coded colours in components.
- Layout: web/desktop gets a left icon rail, main content, a right queue panel and a bottom player bar; Android gets bottom tabs,
  a mini player and a full-screen player. `useResponsive` picks the layout by width.
- **Playback is `expo-audio`** on the web and Android (decided after v1's first build, replacing react-native-track-player plus a
  hand-written `<audio>` engine): one API, a native playlist that moves to the next song with the screen off, lock-screen and
  notification controls, and Media Session on the web. Background playback needs a development build, not Expo Go.

### Electron (`rabbithole.desktop`)

- A thin shell: main process + preload script. No webpack boilerplate (the UI is the Expo web build).
- `contextIsolation: true`, `nodeIntegration: false`. The preload exposes only what's needed (media keys now, desktop cache later).
- First run asks for the server URL (default `https://rabbithole.bregan.me`).
- Packaged with electron-builder (Windows NSIS installer), published to GitHub Releases, auto-updated with `electron-updater` (checks at start and every 4 hours; Settings shows the version, Check for updates and Restart to update, and the rail shows when an update is ready).

### Auth

- Sign-in validates the Navidrome username/password with Subsonic `ping`, then creates/updates the local `User`.
  The password is stored encrypted (ASP.NET Data Protection, keys persisted in Postgres) because Subsonic token auth
  needs `md5(password + salt)`.
- **Web:** JWT access token + HttpOnly refresh token in cookies, refreshed on 401 (Orbit's pattern).
- **Android/desktop:** the same login endpoint returns the tokens in the body when the client asks for them; the app keeps them in
  `expo-secure-store` and sends `Authorization: Bearer`. The API accepts either a cookie or a bearer token.
- The web app is on a different origin from the API, so the API allows that one origin (the `WebAppUrl` setting) with credentials.
  Native clients don't need CORS (not a browser origin).
- Public internet hardening, part of v1, not extras:
  - Login rate limiting / lockout (per IP and per username) so Rabbithole can't be used to brute-force Navidrome.
  - `ForwardedHeaders` configured to trust NPM, so scheme, `Secure` cookies and client IPs are right.
  - HSTS. Navidrome itself is never exposed; everything goes through the API.
  - Hangfire dashboard behind auth (or LAN only).

### Streaming and caching

- `GET /api/player/Stream?songId=...&quality=...` proxies Navidrome's `stream` with **Range** passthrough (seeking), and maps quality to
  `format`/`maxBitRate` (Navidrome transcodes). Stable URLs and headers per song + quality so cached copies are recognised.
- Cover art proxied with long cache headers.
- **Behaviour:** the current song streams straight away and is cached as it plays; the next **N** songs (default 3) download in the background.
  A cached song plays from disk. The cache is size-capped (default 2 GB) and evicts least recently played songs.
- **Per-device settings:** preload count, cache size, clear cache, stream quality on Wi-Fi vs mobile data, preload only on Wi-Fi.

| Platform | Current song | Next N |
|---|---|---|
| Android | `expo-audio` streams it | `cacheManager.native` downloads to the app cache dir (`expo-file-system`); queue items switch to the local file when ready |
| Desktop | Streams | Same as web for v1 (a disk cache via the preload script can come later) |
| Web | Streams | Prefetched into Cache Storage (best effort: the browser controls eviction) |

- **Pinned downloads (built after v1):** download an album, a playlist or the liked songs from its page, its menu or Library →
  Downloaded. Downloads stay until removed (no size cap or eviction), use their own quality setting, follow changes to the
  playlist or album whenever its page is fetched, and open and play with no connection. Settings shows the space used and
  free, with Remove all. Android saves them under the app's documents directory; the web keeps them in Cache Storage.
- **Android specifics:** foreground service type `mediaPlayback` (Android 14+); prompt to exclude the app from battery optimisation
  on aggressive OEMs.
- **Scrobbling:** Subsonic `scrobble` with `submission=false` when a song starts (now playing) and `submission=true` once it passes
  half its length or 4 minutes.
- **Queue persistence:** Subsonic `savePlayQueue` / `getPlayQueue` (Navidrome supports these), so the queue follows the user across devices.

---

## Design

Full mockups on the design canvas linked at the top.

- **Identity:** not Spotify. One surface with hairline dividers (no floating panels), slim icon rail, numbered section headings
  (`01 Recently played`), mono labels for times, counts and cache status.
- **Type:** Bricolage Grotesque (headings), Inter (body), JetBrains Mono (labels, times, status).
- **Web/desktop home:** greeting header ("Evening, Bestie") with library stats and Shuffle library / Shuffle liked; Recently played;
  Recently added; On repeat. Queue panel on the right showing each song as `CACHED`, `64%` or `STREAM`.
- **Player bar:** song + favourite on the left; shuffle, previous, play, next, repeat with the seek bar (buffered segment shown) in the
  centre; quality badge, queue toggle and volume on the right.
- **Android:** bottom tabs (Home, Search, Library) with a red bar on the active tab; mini player above them with a red progress line;
  full-screen player with the logo's rings behind the cover and an "Up next" sheet that swipes up into the queue.
- **Themes:** Dark (default, warm black `#100E0D`), Light (paper `#F6F2EE`), Midnight (navy `#0B1020`), OLED (true black), Slate (cool grey).
  Accent is chosen separately: Red (default `#E8423F`), Orange, Pink, Teal, Blue, Green. Settings: follow system light/dark;
  Android wallpaper colours.
- **Logo: Rabbit in the hole.** Offset red rings sinking into a dark hole with a cream rabbit head inside. Below ~48 px drop the face and
  inner ears. Assets to produce: Play Store icon (512), round launcher icon (adaptive foreground/background), Android 13 themed
  (monochrome) icon, notification icon, web favicon (16/32), Electron app icon.

---

## Integrations

v1 uses **Navidrome** only. The rest are for discovery later, kept here so the lessons aren't lost.

| Service | Use | Notes |
|---|---|---|
| **Navidrome** (Subsonic API) | Sign-in, library, playlists, streaming, cover art, scrobbling, stars, play queue | Token auth is `md5(password + salt)`, so the password is stored reversibly (Data Protection). Errors arrive as HTTP 200 with `status: "failed"`; code 40 = wrong credentials, 70 = not found. Binary endpoints (stream, cover art) report errors as a JSON/XML body. `createPlaylist` with an existing `playlistId` replaces its songs. No podcast support. |
| **Deezer** (artist graph) | Artist search, related artists, top tracks, previews | `DeezerUrl` setting (`https://api.deezer.com`). Preview URLs are signed and expire: the API fetches a fresh one on every play and proxies the audio. Errors are 200 with an `error` object (800 = not found). ~50 requests / 5 s, so graphs and top tracks are cached for 6 hours. |
| **ListenBrainz** (later) | Top artists, Weekly Exploration | `/1/stats/user/{name}/artists` returns 204 until calculated. Weekly Exploration in `/1/user/{name}/playlists/createdfor`, refreshed Mondays. Consider a user token to prove ownership. |
| **Lidarr** (requests) | Requests, interactive search | `LidarrUrl`, `LidarrApiKey`; optional `LidarrQualityProfileId`, `LidarrMetadataProfileId`, `LidarrRootFolderPath` (else the first root folder and its defaults) and `LidarrWeeklyRequestLimit` (a cap over a rolling week; none unless it is set). An album request posts the lookup album with its artist (artist monitoring none), so only that album is monitored; an artist request is their whole discography: a new artist is added monitoring `all`, and for one Lidarr already has every album (`GET /api/v1/album?artistId=`) is monitored and the incomplete ones searched. Lidarr only downloads whole albums, so a song from Discover or the graph is requested as its album (found on Deezer with `/search/track` when the album isn't known). Interactive search is `GET /api/v1/release?albumId=` (slow: it waits for every indexer) and a grab is `POST /api/v1/release` with the guid and indexer id, which Lidarr only remembers for 30 minutes. Releases don't report a track count: it's read from the title where it says. Rabbithole scores each release (track count, size for its format and the album's length, quality, rejections, seeders, Soulseek first when equal) and recommends one. |
| **slskd** (Soulseek, via Tubifarry in Lidarr) | Soulseek connection status | `SlskdUrl`, `SlskdApiKey` (`X-API-Key`). `GET /api/v0/server` for the state, `PUT` to reconnect, which needs a readwrite key. While it's disconnected, Soulseek results are shown as unavailable. Tubifarry's releases come through Lidarr with protocol `SoulseekDownloadProtocol`. |
| **AudioMuse-AI** (later) | Sonic similarity | `GET /api/similar_tracks?item_id=...&n=...` with the Navidrome song id. Optional Bearer token. 404 for songs not analysed yet. |

Compare artist names and titles across services only through the shared normalisation helpers.

---

## Conventions

**Code conventions live in `CLAUDE.md`**, rewritten to match ShutterStream, Orbit and RetroTrack. In short: ShutterStream first, then Orbit and RetroTrack.
Small components, DI with interfaces, one type per file, block-scoped namespaces, primary constructors, `Result`/`Result<T>`
instead of exceptions, thin controllers, DTO folders, third-party clients behind interfaces, EF Core + Npgsql + lazy loading,
Hangfire, Serilog, NUnit + Moq + Testcontainers with a fresh migrated database per test.

**Frontend (replaces the Vite + Mantine section):**
- Expo + Expo Router + TypeScript, TanStack Query, dayjs, `@expo/vector-icons` or inline SVG icons via `react-native-svg`.
- Orbit/RetroTrack patterns: `apiClient` (401 → refresh → retry once; "can't reach the API" on 502/503/504; request timeout),
  `QueryKeys` enum, `useMutationPost/Put/Patch/Delete`, `notificationHelper`, interfaces mirroring the C# DTOs.
- Route files in `app/` orchestrate data; feature components only render from props.
- Styles in `styles/<feature>.ts` from theme tokens; no colours in components.
- `.native.ts` / `.web.ts` for platform differences, behind one hook.
- Lint: `expo lint` with `--max-warnings 0`, single quotes, no semicolons; `tsc --noEmit`.

**No Aspire.** Local dev works like the other projects: `Program.cs` starts a Postgres Testcontainer under `#if DEBUG` (memory Hangfire,
seeded database), production reads `RabbitholeConnString` and runs migrations, and the Expo dev server runs on its own (`npx expo start`).
External API clients live in `Helpers/` (like ShutterStream's `GeminiCaptionHelper`), not a separate `ThirdParty/` folder.

---

## Release pipelines (copied from RetroTrack)

- **`ci.yml`** (PRs and pushes to main): `api` (restore, `dotnet format --verify-no-changes`, build, test), `app` (`npm ci`,
  `expo lint --max-warnings 0`, `tsc --noEmit`, `expo export -p web`, advisory `expo install --check`), `desktop` (lint, build), `images` (both Dockerfiles).
- **`PushToDocker.yml`**: build and push `ghcr.io/bregann/rabbitholeapi:latest` and `rabbitholeweb:latest`, built on GitHub's runners.
- **`release-android.yml`**: manual "Run workflow" with a track choice (internal/alpha/beta) and optional release notes. Runs on the
  self-hosted Windows runner: Node, Java 17, Android SDK check, `npm ci`, next `versionCode` from Google Play, `expo prebuild`,
  long-path CMake fix, upload keystore signing, `gradlew bundleRelease`, upload with `r0adkll/upload-google-play`, keep the `.aab` as an artifact,
  delete the keystore. Promote to production by hand in Play Console. Package name `com.bregan.rabbithole.app`.
- **`release-desktop.yml`**: every push to main that changes the desktop app releases it as `<year>.<month><day>.<n>` (UK date, nth release that day, e.g. `2026.1213.1`; three plain numbers because Windows and the updater need them), tagged `desktop-v<version>` and published with `electron-builder --publish always` to that tag's GitHub Release. A manual run releases without a change, or builds the installer without releasing it.
  Code signing: none at first (SmartScreen warning), Azure Trusted Signing later if wanted.
- **`expo-sdk-check.yml`**: weekly; opens/updates/closes an issue when the Expo SDK or its packages fall behind (Renovate leaves Expo alone).
- Secrets: `PLAY_SERVICE_ACCOUNT_JSON`, `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD` (new keystore and Play listing for Rabbithole).
- **Play Store requirements:** a demo Navidrome account for review ("App access"), the `mediaPlayback` foreground service declaration
  with a demo video, a privacy policy (e.g. `rabbithole.bregan.me/privacy`), the data safety form, and the current target API level.
  A personal developer account created after Nov 2023 needs a closed test with the required number of testers for 14 days before
  the first production release.

---

## Nginx Proxy Manager

- Proxy host for `rabbitholeapi.bregan.me` → `rabbitholeapi`'s port 8080, with SSL.
  Advanced: `proxy_buffering off;` so audio Range requests and seeking pass straight through.
- Proxy host for `rabbithole.bregan.me` → `rabbitholeweb`'s port 8080, with SSL.
- Websockets on (remote control uses a websocket to `/hubs/remote`; Jam will too).

---

## Lessons from attempt one

- **Build in vertical slices that run end to end.** Writing the whole app without compiling was the first attempt's mistake.
- **Config lives in the database:** only the connection string and JWT values are env vars. Everything else, `NavidromeUrl` included,
  is a row in `EnvironmentalSettings` (added by hand in production, seeded in DEBUG), as in ShutterStream.
- **Make a dead API obvious:** the API client has a timeout and says "can't reach Rabbithole" on 502/503/504 instead of spinning forever.
- **`dotnet format`:** `dotnet_sort_system_directives_first = false`, so usings sort alphabetically (`Microsoft`, `Rabbithole`, `Serilog`, `System`).
- **NUnit analyzer** wants disposables released in a `[TearDown]` method.
- **React lint:** no `setState` inside `useEffect` to sync from props; seed state from props and remount with a `key`.

---

## Build order (v1)

1. **Skeleton:** empty solution (Core, Domain, Tests) with the `#if DEBUG` Testcontainer setup, Expo app skeleton with theme tokens, single image
   builds, CI green.
2. **Sign-in:** Navidrome login, cookies for web and tokens for Android, refresh, rate limiting, forwarded headers; a "who am I" screen
   on web and Android.
3. **Library:** artists, albums, songs, search, cover art; album/artist pages; the home sections.
4. **Player:** stream proxy with Range, `usePlayer` (web + native), player bar / mini player / full player, queue, scrobbling,
   Media Session and lock screen controls, play queue persistence.
5. **Cache:** stream-then-cache, preload next N, per-device settings.
6. **Playlists:** view, play, create, rename, delete, edit, reorder.
7. **Themes and settings:** all five themes, accent picker, follow system, wallpaper colours.
8. **Desktop:** Electron shell, server URL setup, media keys, release workflow, auto-update.
9. **Android release:** icons, privacy policy, Play listing, release workflow, internal track.

## Casting (next, after v1)

Play to speakers and TVs on the home network: **DLNA/UPnP renderers, Chromecast and Sonos**.

- **Each app controls its own casting**, not the server. Every household member casts from their own device to the speaker
  they choose. The container sits on Docker networks with no view of the home network, so it couldn't discover devices anyway.
- **Signed cast links.** A speaker fetches the audio itself and can't send our cookie or bearer token, so
  `POST /api/Player/GetCastLinks` returns per-song links (`CastStream`, `CastCoverArt`) carrying a Data Protection token that
  grants one song or cover, as one user, for 24 hours. No account token reaches the speaker. Links are built on the address the
  app reached the API on (`rabbitholeapi.bregan.me` in production), so nothing has to be configured.
- **Engines.** Local playback and each cast type implement the same `AudioEngine` interface; `player/activeEngine.ts` holds the one
  in use, and the player hands over (same song, same position) when it changes. The queue stays in the app.
- **Keeping the queue moving** with the phone asleep: Chromecast gets the upcoming songs in its own queue, DLNA renderers get the next
  song pre-loaded (`SetNextAVTransportURI`), Sonos gets its own queue.
- **Where each works:**

  | | Chromecast | Sonos | DLNA |
  |---|---|---|---|
  | Android | Google Cast SDK (`react-native-google-cast`) for sessions and playback; `modules/cast-scan` finds the devices (active MediaRouter scan) and selects one | `modules/ssdp` + UPnP over HTTP | same |
  | Desktop app | Main process: mDNS discovery and the Cast protocol over TLS; the page drives it through the preload bridge | Main process: SSDP and HTTP to the speaker | same |
  | Chrome | Google's Cast sender SDK; Chrome shows its own device dialog | can't (no UDP, no cross-origin requests) | can't |

- Sonos is listed by **group** (as the Sonos app shows them) and always played through the group's coordinator.
- Volume stays on the speaker (its buttons or app). Queue changes other than adding to the end re-load the speaker's queue at the
  current position (a short re-buffer).

To check: speakers must reach `https://rabbitholeapi.bregan.me` from inside the network (hairpin NAT or local DNS), and some
older DLNA TVs only play plain `http`. With the phone asleep, the app stops polling DLNA and Sonos (no foreground service yet):
Sonos carries on through its own queue, a DLNA renderer through one pre-loaded song.

**Remote control between devices** (built): every signed-in Rabbithole (web, desktop, Android) shows up under *Your devices*
in the player bar and on now playing. Pick another device to control it (play/pause, next, previous, seek, volume), or pick
*This device* to move what's playing here (the other device pauses and saves the queue; this one picks it up at the same spot).
It runs over a SignalR websocket; the device list is in memory, so it needs a single API instance.

**Android Auto and car auto-play** (`modules/android-auto`): a native Media3 media library service with its own player, since
expo-audio has no browse tree. The car shows four tabs (Home with "Carry on listening" and the shuffles, Playlists, Albums, Liked),
supports search and voice ("play ... on Rabbithole"), and resumes the saved queue when the car connects or a Bluetooth play button is
pressed. It signs in with its own refresh token (`Auth/CreateCarSession`), linked by the app after sign in, so it works with the app
closed. When the car connects while the app is open, the app hands over its queue and position and pauses; opening the app again
after the car has played loads the car's saved queue. Covers reach the car through a content provider that downloads them signed
in. Not yet tried in a car: check it with the Desktop Head Unit (DHU) before the first release that has it.

## Later (v2+)

1. Pinned offline downloads ("keep this album/playlist on the device").
2. Discovery: ListenBrainz private weekly playlist. (The Rabbithole graph, Deezer previews, Lidarr requests with a weekly cap and
   Soulseek status, and AudioMuse "songs that fit this playlist" under your own playlists, with one-tap add, are built, and so is
   "not for me": song and artist menus, a list under Settings; radio, library shuffle and Made for you leave them out, and they
   come out of the queue straight away.)
3. ~~Podcasts (subscriptions, refresh job, progress, same queue as songs).~~ Built: follow by iTunes search (`PodcastSearchUrl`) or
   feed link, hourly refresh, per-user progress, speed and skip buttons, episodes in the same queue as songs.
   Audiobooks built the same way, without another server: a folder mounted into `rabbitholeapi` (path in the
   `AudiobooksPath` setting), scanned at start and every 6 hours, chapters from the files' chapter marks or one per file, and each
   user's place saved as they listen. Audiobookshelf stays an option if its apps are ever wanted.
4. Lyrics (OpenSubsonic `getLyricsBySongId`, LRCLIB fallback), remote control between devices (built), household Jam, yearly wrap-up.

## Open questions

- **Electron content:** load the live site (always current, needs the server) or bundle the web build? Built as: load the live site.
- **Desktop platforms:** Windows only, or Linux/macOS too?
- **Desktop code signing:** accept the SmartScreen warning for now, or set up Azure Trusted Signing?
- **Play developer account:** personal or organisation (affects the closed-testing requirement)?
- **ListenBrainz** (when discovery arrives): prove ownership with a user token?
