# Rabbithole — Project Conventions

Rabbithole is a self-hosted music player for a household. Two Docker containers: `rabbitholeapi` (the API, at
`rabbitholeapi.bregan.me`) and `rabbitholeweb` (the web app, at `rabbithole.bregan.me`). The same Expo codebase builds the
web and Android apps, and an Electron shell wraps the web app for desktop.
Everyone signs in with their own **Navidrome** account and plays their own library and playlists. Navidrome stays the
music server; discovery (Deezer, ListenBrainz, Lidarr, AudioMuse) and podcasts come after v1.

**`docs/BRIEF.md` is the product plan** (scope, decisions, design, build order). This file is how the code is written.

Rabbithole follows the same architecture as Ben's other projects. **Follow them strictly; when in doubt, copy them:**
- **ShutterStream**: the newest backend. `Result` instead of exceptions, `ResultExtensions`, Program.cs layout, tests.
- **Orbit**: Expo app patterns (`orbit.app`), app token auth (`RefreshAppToken`), test infrastructure.
- **RetroTrack**: Expo app (`retrotrack.app`), Android release pipeline, Electron release, Expo SDK check.

Orbit's and RetroTrack's exception-based controllers (`GlobalExceptionHandler`, try/catch) are the old style. Do not copy those.

Core principles:
- **Small components.** One responsibility per class/component/file. If a file is doing two jobs, split it.
- **Everything through DI.** Every service and helper has an interface and is injected. No `new`-ing services, no statics with state.
- **Split properly.** Controllers, services, DTOs, models, interfaces, enums each live in their own folder, one type per file.
- **Tests for every service.** No service ships without an integration test fixture.
- **Vertical slices.** Build one feature end to end (API → app on web and Android) and get it running before starting the next.

---

## Solution layout

```
Rabbithole.sln
├── Rabbithole.Core/                 # ASP.NET Core API host — thin
│   ├── Controllers/
│   ├── Extensions/ResultExtensions.cs, HubResultExtensions.cs
│   ├── Hubs/                        # SignalR hubs (RemoteHub) and their IRemoteClientNotifier implementation
│   ├── RateLimitPolicies.cs
│   └── Program.cs
├── Rabbithole.Domain/               # All business logic
│   ├── Assets/Fonts/                # The app's fonts (SIL OFL), embedded for images the API draws (the wrap-up share image)
│   ├── Database/
│   │   ├── Context/AppDbContext.cs
│   │   ├── Models/
│   │   └── Migrations/
│   ├── DTOs/<Feature>/Requests/     # <Action>Request.cs — what the API accepts
│   ├── DTOs/<Feature>/Responses/    # <Action>Dto.cs — what the API returns (with its ...Item types in the same file)
│   ├── DTOs/<Feature>/              # Internal service types that never cross the API (e.g. StreamResult)
│   ├── DTOs/Shared/                 # ...Item types used by several features
│   ├── DTOs/<Upstream>/             # Upstream API shapes, e.g. DTOs/Navidrome (like ShutterStream's DTOs/Gemini)
│   ├── Enums/
│   ├── Exceptions/                  # Only genuinely exceptional types (ExternalServiceException)
│   ├── Extensions/
│   ├── Helpers/<Area>/              # Our helpers AND external API clients, grouped: Anthropic, Audiobooks, Auth, AudioMuse, Deezer, Discord, ElevenLabs, Gemini, Http, Images, Lidarr, ListenBrainz, Loudness, Lrclib, Navidrome, Podcasts, Processes, ProjectMonitor, Requests, Settings, Slskd, Startup, Stations, WrapUp, YouTube
│   ├── Interfaces/Api/<Feature>/    # I<Name>Service.cs
│   ├── Interfaces/Helpers/<Area>/   # I<Name>Helper.cs / I<Name>Client.cs, same groups as Helpers/
│   ├── MockNavidrome/               # DEBUG-only stand-in Navidrome (MockNavidromeClient) for running with no server
│   ├── MockListenBrainz/            # DEBUG-only stand-in ListenBrainz, used alongside the mock Navidrome
│   ├── MockPodcasts/                # DEBUG-only podcast feeds, directory search and episode audio, used alongside the mock Navidrome
│   ├── MockAudiobooks/              # DEBUG-only audiobooks folder, written to the temp folder when AUDIOBOOKS_PATH isn't set
│   ├── MockAudioMuse/               # DEBUG-only stand-in AudioMuse, used alongside the mock Navidrome
│   ├── MockLidarr/                  # DEBUG-only stand-in Lidarr (catalogue, releases, downloads), when LidarrUrl is empty
│   ├── MockSlskd/                   # DEBUG-only stand-in slskd that drops its Soulseek connection now and then
│   ├── MockDeezer/                  # DEBUG-only stand-in Deezer (related artists, top tracks, previews)
│   ├── MockLrclib/                  # DEBUG-only stand-in LRCLIB, used alongside the mock Navidrome
│   ├── MockYtDlp/                   # DEBUG-only stand-in yt-dlp (pretend downloads), when YouTubeDownloadPath is empty
│   ├── MockStationHost/             # DEBUG-only stand-in station host: canned lines and generated speech, when their keys are empty
│   ├── Results/Result.cs            # Result / Result<T> (copied from ShutterStream)
│   └── Services/<Feature>/
├── Rabbithole.Tests/
│   ├── Infrastructure/              # TestContainerSetup, DatabaseIntegrationTestBase, TestDatabaseSeedHelper, MockFactory
│   ├── Services/<Feature>/          # <Service>IntegrationTests.cs
│   ├── Helpers/<Area>/              # Helper and client tests (e.g. NavidromeClientTests with a mocked HttpMessageHandler)
│   ├── MockNavidrome/               # MockNavidromeClientTests
│   ├── MockListenBrainz/            # MockListenBrainzClientTests
│   ├── MockPodcasts/                # MockPodcastClientsTests
│   ├── MockAudioMuse/               # MockAudioMuseClientTests
│   ├── MockLidarr/, MockSlskd/, MockDeezer/
│   ├── MockStationHost/             # MockStationHostTests
│   ├── MockLrclib/                  # MockLrclibClientTests
│   └── Extensions/                  # Plain unit tests
├── rabbithole.app/                  # Expo app: web + Android
├── rabbithole.desktop/              # Electron shell around the web app
├── docs/BRIEF.md
├── docs/PLAY_STORE.md               # Play listing, data safety and release checklist; graphics in docs/play/
├── Dockerfile.api                   # rabbitholeapi: dotnet publish → aspnet
├── Dockerfile.web                   # rabbitholeweb: expo export -p web → nginx (docker/web/nginx.conf)
├── docker-compose.example.yml
├── unraid/rabbitholeapi.xml, rabbitholeweb.xml
├── .editorconfig
├── renovate.json
└── .github/
    ├── workflows/                   # ci.yml, PushToDocker.yml, release-android.yml, release-desktop.yml, expo-sdk-check.yml
    └── scripts/                     # play-next-version-code.mjs, android-release-signing.mjs (from RetroTrack)
```

Features (use these names for folders across Domain, Tests and the app; never name a feature `System`, it shadows the .NET namespace):
- **v1:** `Auth`, `Home`, `Library` (artists, albums, songs, genres, release years and decades, search, cover art), `Playlists`, `Player` (stream, scrobble, play queue), `Settings`.
- **Discovery (in progress):** `Discover` (ListenBrainz made-for-you playlists and top artists, matched to the library),
  `Radio` (similar songs from the library for a song, album or artist: AudioMuse, else Navidrome), the artist graph
  (Deezer related artists and previews, in `Discover`) and `Requests` (Lidarr requests with an optional weekly cap, artist pages like Lidarr's that add an artist unmonitored when opened and never remove or unmonitor anything, interactive release
  search and Soulseek status from slskd). "Songs that fit this playlist" (`PlaylistSuggestionsService`, under `Playlists`)
  reuses radio's similar songs, seeded from songs spread through the playlist.
- **After v1:** `Lyrics` (Navidrome's lyrics, then LRCLIB's; synced lyrics follow the song on now playing),
  `Feedback` ("Not for me": songs and artists that radio, library shuffle and Made for you leave out; `IBlocklistService` gives
  other features the list, matched by id and by `NormaliseArtistName()` / `NormaliseTitle()`),
  `Podcasts` (Rabbithole's own: Navidrome has none. Follow by directory search or feed link, hourly refresh job, per-user progress,
  episodes in the same queue as songs),
  `Audiobooks` (Rabbithole's own, from a folder mounted into the API: a scan job, chapters from tags or files, per-user
  progress, parts in the same queue as songs, and uploads from the app),
  `WrapUp` (the yearly wrap-up, from Rabbithole's listen history plus earlier listens copied from ListenBrainz; saves the
  year's top 100 songs in the library as a playlist, and draws a story-sized share image with SkiaSharp: the logo, top five
  songs and artists, minutes listened and songs played; a download on the web and desktop, the share sheet on Android),
  `Stations` (tune in to Rabbithole Radio, the whole library, or a decade, genre or playlist: batches of shuffled songs with a
  goofy host's breaks between them every 3 to 5 songs (idents, up next, that was, time checks, made-up weather, adverts and the
  like). Lines are written by Claude Haiku or Gemini (`StationHostWriter`), read by ElevenLabs, and kept in Postgres to be reused:
  each kind of break about each subject keeps a small pool that gains at most one line a day (reused the rest of the time), and a
  new clip is recorded by a Hangfire job only while its pool isn't full. `StationVoiceService` keeps the voice inside the
  ElevenLabs plan's characters: it checks what's left before a line is written and rests the voice (`IStationVoicePauseHelper`)
  until the month resets, so nothing new is written or spoken and the clips already made keep playing), and speaks at most two
  lines at once (`IStationVoiceGateHelper`), inside every plan's limit on requests running together.
- **Desktop:** `Discord` (Rich Presence: the server's Discord application id and short cover links Discord can fetch).
- **Remote** (remote control between devices): a SignalR hub, not a controller. See *Remote control* below.

DTOs used by several features (e.g. `AlbumSummaryItem`, `SongItem`, `PlaylistSummaryItem`) live in `DTOs/Shared`.

---

## Backend (C#)

### Style
- .NET latest, `Nullable` and `ImplicitUsings` enabled, `LangVersion latest`.
- Follow `.editorconfig` (copied from ShutterStream): 4-space indent, LF, final newline.
  `dotnet_sort_system_directives_first = false`, so usings sort alphabetically (`Microsoft`, `Rabbithole`, `Serilog`, `System`).
- **Block-scoped namespaces** (`namespace X { ... }`). Namespace must match the folder.
- **Primary constructors** for DI: `public class LibraryService(AppDbContext context, INavidromeClient navidromeClient) : ILibraryService`.
- One public type per file. File name = type name.
- XML `<summary>` comments on anything whose purpose isn't obvious (ShutterStream style); comments explain *why*.
- CI runs `dotnet format --verify-no-changes`. Format before committing.

### Program.cs (same shape as ShutterStream's)
- **Serilog** first: async file sink at `/app/Logs/log.log` (7-day retention), console, Seq at `http://192.168.1.20:5341`,
  enriched with `Application = "Rabbithole-Api"` (+ `-Test` in Development).
- Controllers, `AddHttpContextAccessor`, Swagger **in DEBUG only**.
- Helpers registered as singletons; external clients with `AddHttpClient<IClient, Client>(c => c.Timeout = ...)`; services **scoped**,
  grouped and commented by feature.
- `AddProblemDetails()` + `app.UseExceptionHandler()`: unhandled exceptions become a generic 500 with no internals exposed.
- JWT bearer auth. The token comes from the `Authorization` header (Android/desktop) or the access-token cookie (web), read in
  `JwtBearerEvents.OnMessageReceived`. On the SignalR hub path only, it can also come from the `access_token` query string
  (the SignalR client sends the Android/desktop token there for websockets).
- Rate limiter with named policies in `RateLimitPolicies` (`Login`). Rabbithole sits behind Nginx Proxy Manager, so configure
  `ForwardedHeaders` (trust the proxy) and partition the login limit by client IP and username.
- **`#if DEBUG`**: start a Postgres **Testcontainer**, use Hangfire memory storage, `EnsureDeleted` + `EnsureCreated`, then
  `DatabaseSeedHelper.SeedDatabase(...)` (guarded so it only runs against the test container's connection string).
- **`#else`**: connection string from the `RabbitholeConnString` env var, Hangfire Postgres storage, `MigrateAsync()` on start.
- `IEnvironmentalSettingHelper.LoadEnvironmentalSettings()` at startup.
- Serve the web app: `UseDefaultFiles()`, `UseStaticFiles()`, then auth, `MapControllers()`, Hangfire dashboard,
  `MapFallbackToFile("index.html")`.
- **CORS for the web app only.** The web app (`rabbithole.bregan.me`) calls the API (`rabbitholeapi.bregan.me`) with cookies, so
  one CORS policy allows the origins in the `WebAppUrl` setting, with credentials (`IAllowedOriginHelper`; DEBUG seeds
  `http://localhost:8081`). The API stops at startup without it. Both addresses are the same site, so the `SameSite=Lax` cookies
  still go with the web app's requests. Android and desktop don't need CORS. The API doesn't serve the web app.
- Hangfire dashboard at `/hangfire` behind basic auth (credentials from `EnvironmentalSettingHelper`); recurring jobs set up in
  `HangfireJobSetup.SetupRecurringJobs()` outside DEBUG.

### Configuration
- Env vars (Unraid template / compose) are only the bootstrap values, as in ShutterStream: `RabbitholeConnString` (needed to reach the
  database at all), `JwtKey`, `JwtValidIssuer`, `JwtValidAudience`.
- **Every other setting lives in the `EnvironmentalSettings` table**, keyed by `EnvironmentalSettingEnum`, via `IEnvironmentalSettingHelper`
  (singleton, loaded at startup). That includes `NavidromeUrl`. Production rows are added to the table by hand; never add a new env var
  or `launchSettings.json` entry for an app setting.
- In DEBUG, the env vars above come from `Properties/launchSettings.json`, and `DatabaseSeedHelper` seeds the settings table
  from a local, gitignored `.env` file (`NavidromeUrl` from `NAVIDROME_URL`, as ShutterStream seeds `GEMINI_API_KEY`).
  `Program.cs` loads the nearest `.env` with DotNetEnv before anything else, and its values win over `launchSettings.json`.
  `.env.example` lists every variable: a new seeded setting gets its line there.
- **Mock Navidrome in DEBUG.** A real Navidrome is the normal dev setup. If the `NavidromeUrl` setting is empty in a DEBUG build, a DEBUG-only
  `INavidromeClient` factory in `Program.cs` hands out `MockNavidromeClient` (`Domain/MockNavidrome`) instead, so the app runs with no server
  (settings load after the container is built, so this has to be decided when the client is resolved, not when it's registered). It accepts any
  username and password, serves a small fixed library (artists, albums, songs and playlists, with generated cover art and short
  generated audio clips so streaming and seeking work), and keeps playlist edits, stars and the play queue in memory. It logs a
  `[Navidrome] Using the mock library` warning at startup. It never exists outside DEBUG, so production still fails fast
  without a URL. With the mock library, `IListenBrainzClient` is `MockListenBrainzClient` (`Domain/MockListenBrainz`) too: any username
  exists, and its playlists mix songs from the mock library with songs it doesn't have. `IAudioMuseClient` is likewise
  `MockAudioMuseClient` (`Domain/MockAudioMuse`); its newest album counts as not analysed yet, so radio's Navidrome fallback can be tried.
  `ILrclibClient` is `MockLrclibClient` (`Domain/MockLrclib`) as well. The made-up lyrics (`MockNavidrome/MockLyrics`) cover every
  case: synced and plain lyrics in Navidrome, synced lyrics only LRCLIB has, instrumentals, and songs with none.
  Lidarr, slskd and Deezer are picked the same way, each by its own setting (`ExternalClientExtensions.AddExternalClientOrMock`):
  `MockLidarrClient` (`Domain/MockLidarr`) knows the mock library's artists plus some the library lacks, answers interactive
  searches with a mix of Soulseek, torrent and Usenet releases (good, short, transcoded, rejected) and "downloads" a grabbed one in
  40 seconds (`Velvet Static` always fails); `MockSlskdClient` is connected for a minute then disconnected for 30 seconds, round
  and round, and Reconnect starts the minute again; `MockDeezerClient` relates the same artists and plays generated previews.
  `MockYtDlpClient` (`Domain/MockYtDlp`) stands in for yt-dlp: any YouTube link is a video (a playlist with "playlist" in it,
  nothing there with "unavailable"), and its downloads take ten seconds and save nothing ("fail" in the link fails half way).
  DEBUG seeds those settings from `LIDARR_URL`, `LIDARR_API_KEY`, `SLSKD_URL`, `SLSKD_API_KEY`, `DEEZER_URL` and
  `YOUTUBE_DOWNLOAD_PATH` (empty = mock).
  The station host is mocked by its keys: `MockHostLineWriter` (`Domain/MockStationHost`) stands in for the chosen writer when
  its key (`AnthropicApiKey` or `GeminiApiKey`) is empty, with canned lines ("decline" in the prompt declines), and
  `MockElevenLabsClient` when `ElevenLabsApiKey` is, speaking a generated clip about as long as the line ("missing" is a voice
  that doesn't exist). DEBUG seeds `ElevenLabsVoiceId` as `mock-voice`, so stations have a host out of the box.
  The podcast clients are `MockPodcasts` too: four made-up feeds at `https://feeds.mock.rabbithole/<slug>.xml`, a directory search
  ("podcast" finds them all), generated artwork and short generated episode audio.
- **Audiobooks folder in DEBUG.** `DatabaseSeedHelper` sets `AudiobooksPath` from `AUDIOBOOKS_PATH` in `.env`, or when that's empty to a small
  folder `MockAudiobooks/MockAudiobookLibrary` writes to the temp folder: a tagged book with a file per chapter, a single file with
  chapter marks, and an untagged book in CD folders. The real scanner reads it, so it's not a mock client.

### Controllers (`Rabbithole.Core/Controllers`)
- Thin. One service call per action. **No business logic, no try/catch, no DbContext.**
- A service that can fail returns a `Result` and the action returns `result.ToActionResult()`. A service that can't fail returns
  the DTO and the action returns `Ok(dto)`.
- `[Route("api/[controller]/[action]")]`, `[ApiController]`, `[Authorize]` on the class (opt out with `[AllowAnonymous]` per action).
- Inject `I<Feature>Service` via primary constructor.
- Query params via `[FromQuery]`, bodies via `[FromBody] <Name>Request`.
- Binary endpoints (stream, cover art) follow ShutterStream's `PhotoImageResult`: the service returns a `Result<...Result>` (an internal
  DTO with the stream, content type and length/range) and the controller returns `File(...)` / the proxied response.

```csharp
namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class PlaylistsController(IPlaylistsService playlistsService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetPlaylistDto>> GetPlaylist([FromQuery] string playlistId)
        {
            var result = await playlistsService.GetPlaylist(playlistId);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> RenamePlaylist([FromBody] RenamePlaylistRequest request)
        {
            var result = await playlistsService.RenamePlaylist(request);
            return result.ToActionResult();
        }
    }
}
```

### Errors: `Result`, not exceptions
- Expected, user-facing failures are part of the method signature: services return `Result` or `Result<T>`
  (`Domain/Results/Result.cs`, copied from ShutterStream).
  - `Result.Fail(...)` → 400, `Result.NotFoundFail(...)` → 404, `Result.ConflictFail(...)` → 409, `Result.UnauthorizedFail(...)` → 401.
  - Generic forms: `Result.Ok(value)`, `Result.Fail<T>(...)`, etc. Check `Success` before reading `Value`.
  - `Error` must always be safe to show the user.
- `Core/Extensions/ResultExtensions.cs` (copied from ShutterStream) maps a failed result to ProblemDetails with the right status
  (`ToActionResult()` / `ToErrorResponse()`). To add a failure kind, add it to `ResultErrorType` and map it there.
- **There is no `GlobalExceptionHandler`.** Genuinely exceptional situations still throw and become a 500: an upstream that's
  unreachable or returns garbage (`ExternalServiceException`), missing config, broken invariants, database failures.
- External clients return `null` (or `false`) for "not found" upstream and let the service decide which `Result` that is.
  Clients never return `Result`.

### Services (`Domain/Services/<Feature>`)
- Every service implements `Domain/Interfaces/Api/<Feature>/I<Name>Service.cs`.
- Get the current user through `IUserContextHelper` (claims), never by passing HttpContext around.
- Keep services focused. More than ~5 dependencies or a few hundred lines → split (e.g. `LibraryBrowseService`, `LibrarySearchService`).
- Return DTOs, never EF models.

### External APIs (`Domain/Helpers` + `Interfaces/Helpers` + `DTOs/<Upstream>`)
Same as ShutterStream (`GeminiCaptionHelper`, `ProjectMonitorClient`) and RetroTrack (`RetroAchievementsHelper`): the client
lives in `Helpers/<Area>/`, its interface in `Interfaces/Helpers/<Area>/`, its request/response shapes in `DTOs/<Upstream>/`.

| Interface | Talks to | When |
|---|---|---|
| `INavidromeClient` | Navidrome Subsonic API: ping, browse (incl. genres and years), search, playlists, stream, cover art, scrobble, star, play queue, lyrics | v1 |
| `ILrclibClient` | LRCLIB public API, no key: lyrics for songs Navidrome has none for. Off unless the `LrclibUrl` setting is there | lyrics |
| `IDeezerClient` | Public API, no key: artist search, related artists, top tracks, previews. Off until the `DeezerUrl` setting exists | graph |
| `IListenBrainzClient` | Public API, no key: user check, made-for-you playlists (JSPF), top artist stats | discovery |
| `ILidarrClient` | v1 API with `X-Api-Key`: lookup, add, monitor, search, interactive search (`release`) and grab, queue, history. Off until `LidarrUrl` + `LidarrApiKey` exist | requests |
| `ISlskdClient` | slskd with `X-API-Key`: Soulseek connection state (`/api/v0/application`, any key), reconnect (`PUT /api/v0/server`, needs slskd's primary key). Off until `SlskdUrl` + `SlskdApiKey` exist | requests |
| `IAudioMuseClient` | Sonic similarity (`/api/similar_tracks`). Optional: off until the `AudioMuseUrl` setting exists | radio |
| `IYtDlpClient` | Not HTTP: runs yt-dlp in the container through `IProcessRunner` (arguments, never a shell) to read a link and save it as m4a into `YouTubeDownloadPath`. A download is queued straight away; its job checks the folder can be written, reads the link, saves it, then has Navidrome scan (`ILibraryScanHelper`; only a Navidrome admin can start one, for anyone else it waits for Navidrome to notice the files) and is done once that finishes. `YouTubeLibrarySync` in the app then loads Home and the library again. Only YouTube links reach it (`IsYouTubeUrl()`). Off until that setting exists | requests |
| `IPodcastFeedClient` | Any podcast's RSS feed (parsed by `IPodcastFeedParser`). Through `PublicNetworkHandler`: never home network addresses | podcasts |
| `IPodcastSearchClient` | The iTunes Search API, no key. Optional: off until the `PodcastSearchUrl` setting exists (then podcasts are added by link only) | podcasts |
| `IPodcastMediaClient` | Episode audio (Range passed through) and podcast artwork from the podcast's own hosts, through `PublicNetworkHandler` | podcasts |
| `IHostLineWriter` | A station host's line: `ClaudeHostLineWriter` (Anthropic SDK, `claude-haiku-5-5`, `AnthropicApiKey`) or `GeminiHostLineWriter` (`generateContent`, `GeminiApiKey`, `GeminiModel`), picked by `StationHostWriter`. A refusal or block is `null` | stations |
| `IElevenLabsClient` | ElevenLabs text to speech with `xi-api-key`: the line as MP3 in the `ElevenLabsVoiceId` voice, and the characters left this month (`/v1/user/subscription`; the key needs User read access). Stations have no host until that voice exists | stations |

Audiobooks aren't an external API: `Helpers/Audiobooks` reads the folder in the `AudiobooksPath` setting. `IAudiobookPathHelper` resolves
stored paths and never lets one leave the folder, `IAudiobookFolderScanner` finds the books (a folder of audio is a book; `CD 1`, `Disc 2`
and `Part 3` folders join the book above; differently named `.m4b` files in one folder are a book each), `IAudioTagReader` reads tags
and chapter marks with ATL.NET, `IAudiobookMetadataReader` turns them into a book (tags first, then the Author/Title folders), and
`Helpers/Http/ILocalFileStreamer` serves a file with Range support. The scan job runs at start and every 6 hours; an unchanged book
(same files, sizes and times) isn't reread, and a missing or empty folder removes nothing, as it's more likely an unmounted share.
Anyone signed in can upload a book (`AudiobookUploadsController`): start it with the title, author and file list, send each file in
8 MB chunks (`PUT UploadChunk`, the raw body, in order), then complete it. `IAudiobookUploadStore` stages files in the hidden
`.uploads` folder inside the audiobooks folder (the scan skips hidden folders), named by index so an uploaded name never touches the
disk unchecked. Completing reads every file (`IAudiobookUploadVerifier`: real audio with a length, a cover that decodes), discards the
whole upload if one fails, moves the book into `Author/Title` (`ToSafeFileName()`) and scans so it's there straight away. There's no
admin approval: the checks are the vetting. Unfinished uploads untouched for a day are cleared by `AudiobookUploadCleanup` (hourly).

- Clients only translate HTTP ↔ `DTOs/<Upstream>` types. No business rules in clients.
- Typed `HttpClient` with an explicit timeout.
- Upstream unreachable / unexpected response → throw `ExternalServiceException`. "Not found" → `null`.
- Subsonic reports errors as HTTP 200 with `status: "failed"` (40 = wrong credentials, 70 = not found); binary endpoints report
  errors as a JSON/XML body. Handle both in `NavidromeClient`.
- Compare names across services only through `NormaliseArtistName()` / `NormaliseTitle()` (`Extensions/StringNormalisationExtensions`).

### Helpers (our own)
- `IUserContextHelper`: current user id / username from claims.
- `IEnvironmentalSettingHelper`: singleton settings from the `EnvironmentalSettings` table.
- `ICredentialProtector`: wraps ASP.NET Data Protection to encrypt the stored Navidrome password (Subsonic token auth needs
  `md5(password + salt)`, so it must be reversible). Keys persist in Postgres (`DataProtectionKeys`) so they survive rebuilds.
  Never store credentials in plain text.
- `ICurrentUserHelper`: the signed-in user's id and decrypted Navidrome credentials in one scoped helper.

### Database (`Domain/Database`)
- EF Core + Npgsql + **lazy-loading proxies**. Navigation properties are `virtual`.
- Models use data annotations: `[Key, DatabaseGenerated(...)]`, `[Required]`, `required` properties, `[ForeignKey("...")]`, `[DeleteBehavior(...)]`.
- Queries project straight into DTOs with `.Select(...)`.
- Updates and deletes use `ExecuteUpdateAsync` / `ExecuteDeleteAsync`; check the affected row count and return `Result.NotFoundFail(...)` when it's 0.
- Store all times as UTC.
- Migrations live in `Database/Migrations`. **Ben creates them with `dotnet ef`; never hand-write or edit a migration.**
- Rabbithole stores only what Navidrome doesn't: users, refresh tokens, encrypted credentials, settings, podcasts (feeds,
  episodes, resized artwork, who follows what and each user's place in each episode) and audiobooks (what the scan found: books,
  files, chapters, resized covers, and each user's place as a file index and position, so it survives a rescan, plus who uploaded which
  book), the listen history (Navidrome only keeps a play count per song), and the station host's recorded clips (text and audio,
  shared by everyone), and how loud each song is (`SongLoudness`, for volume levelling). Library data, playlists, stars and the play
  queue stay in Navidrome.

### DTOs (`Domain/DTOs/<Feature>`)
- Requests: `DTOs/<Feature>/Requests/<Action>Request.cs`, namespace `...DTOs.<Feature>.Requests`.
- Responses: `DTOs/<Feature>/Responses/<Action>Dto.cs` (e.g. `GetAlbumDto`), namespace `...DTOs.<Feature>.Responses`.
- `...Item` types that belong to one response live **in that response's file** (e.g. `AlbumSongItem` inside `GetAlbumDto.cs`).
  `...Item` types used across features live in `DTOs/Shared/`, one per file.
- Internal types that never cross the API sit directly in `DTOs/<Feature>/`.
- Upstream shapes in `DTOs/<Upstream>/` may group one service's types in a file; their properties are nullable/defaulted, never `required`.
- Use `required` properties; arrays default to `[]`. Return arrays, not `List<T>`.

### Auth (same as Orbit)
- Sign in with the **Navidrome** username/password: `AuthService` validates via Subsonic `ping`, then creates/updates the local `User`
  and stores the encrypted password. No separate registration.
- JWT access token + refresh token (rotated on every refresh, stored in `UserRefreshTokens` as in ShutterStream).
- **Web:** access token and HttpOnly refresh token in cookies; refresh on 401 via `RefreshToken`.
- **Android/desktop:** tokens returned in `LoginUserResponse`, kept in `expo-secure-store`, sent as `Authorization: Bearer`;
  refresh via `RefreshAppToken` with the refresh token in the body.
- **Android Auto:** the car service has a sign-in of its own (`CreateCarSession`, a separate refresh token family), kept encrypted with an
  Android Keystore key, so its refreshes never revoke the app's. Signing out of the app revokes it too.
- Login is rate limited (`RateLimitPolicies.Login`).

### Scheduled jobs
- Hangfire (Postgres storage in production, memory in DEBUG). Recurring jobs registered in `HangfireJobSetup.SetupRecurringJobs()` against
  **interfaces**. Job services fan out per user and must be idempotent.

### Logging
- Interpolated strings with an `[Area]` prefix, not message templates: `Log.Information($"[Player] Scrobbled {songId} for {username}");`

---

## Tests (`Rabbithole.Tests`)

Same as ShutterStream and Orbit:
- **NUnit + Moq + Testcontainers (PostgreSQL).** `Using Include="NUnit.Framework"` in the csproj.
- `TestContainerSetup` (`[SetUpFixture]`) starts one Postgres container for the whole run.
- `DatabaseIntegrationTestBase` gives every test a **fresh migrated database** (`EnsureDeletedAsync` + `MigrateAsync`) and exposes
  `DbContext`, `CustomSetUp()` and `CustomTearDown()`. Disposables are released in the `[TearDown]` method (NUnit analyzer).
- `TestDatabaseSeedHelper` has small, focused seed methods (`SeedTestUser`, ...). Seed the minimum.
- `MockFactory` creates mocks for external dependencies only (`CreateNavidromeClient()`, `CreateUserContextHelper()`,
  `CreateBackgroundJobClient()`, ...).
- **Never mock the database or `DbSet`s.**
- One `<Service>IntegrationTests` fixture per service under `Services/<Feature>/`; client tests under `Helpers/` with a mocked `HttpMessageHandler`.
- Test names: `Method_Scenario_ExpectedResult` (e.g. `RenamePlaylist_WhenPlaylistMissing_ShouldReturnNotFound`).
- Arrange / Act / Assert comments; NUnit constraint syntax (`Assert.That(x, Is.EqualTo(y))`).
- Every service method gets a happy-path test **and** its failure cases: assert `result.Success`, `result.ErrorType` and
  `result.Error` for each `Result` failure, and `Assert.ThrowsAsync` only for genuinely exceptional paths.

```csharp
namespace Rabbithole.Tests.Services.Playlists
{
    [TestFixture]
    public class PlaylistsServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private PlaylistsService _playlistsService = null!;
        private Mock<INavidromeClient> _navidromeClient = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _playlistsService = new PlaylistsService(_navidromeClient.Object, MockFactory.CreateCurrentUserHelper().Object);
        }

        [Test]
        public async Task GetPlaylist_WhenPlaylistMissing_ShouldReturnNotFound()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetPlaylist(It.IsAny<NavidromeCredentials>(), "missing")).ReturnsAsync((NavidromePlaylist?)null);

            // Act
            var result = await _playlistsService.GetPlaylist("missing");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Playlist not found"));
        }
    }
}
```

---

## App (`rabbithole.app`)

One **Expo** (Expo Router, TypeScript) codebase builds the **web** app (its own nginx container) and the **Android** app.
Structure and habits follow `orbit.app` and `retrotrack.app`.

```
rabbithole.app/
├── app/                             # Expo Router routes
│   ├── _layout.tsx                  # providers: QueryClient, Auth, Theme, Player
│   ├── (auth)/login.tsx
│   ├── (tabs)/_layout.tsx           # web/desktop: icon rail + queue panel + player bar; Android: bottom tabs + mini player
│   ├── (tabs)/index.tsx | search.tsx | library.tsx
│   ├── (stack)/album/[id].tsx | artist/[id].tsx | playlist/[id].tsx | now-playing.tsx | settings.tsx
│   └── privacy.tsx                  # public privacy policy (Google Play links to it); text in constants/privacyPolicy.ts
├── components/<feature>/            # small, render-only feature components
├── components/common/               # small building blocks: Button, IconButton, Icon, Cover, Chip, SectionHeader, StateView, TextField, ...
├── components/media/                # song, album, artist and playlist rows, tiles and lists shared across features: TrackRow, TrackList, MediaTile, ...
├── components/menus/                # the song and collection action menus (right-click / long-press) and their parts
├── components/modals/               # ModalSheet and the generic modals built on it (ConfirmModal, TextInputModal)
├── components/player/               # PlayerBar, MiniPlayer, QueuePanel, SeekBar
├── components/stations/             # the Radio page's stations: StationHero (Rabbithole Radio), StationTile, OnAirBadge, OnAirBar (Stop)
├── constants/theme.ts               # themes (Dark, Light, Midnight, OLED, Slate), accents, Theme type
├── context/                         # authContext.tsx, themeContext.tsx, playerContext.tsx, remoteContext.tsx
├── helpers/api/                     # apiClient (401 → refresh → retry once, Orbit's), apiError, queryHelper, QueryKeys, mediaUrls
├── helpers/auth/                    # keychainHelper + sessionTransport (native: secure store + bearer; web: cookies), sessionEvents
├── helpers/storage/                 # preferenceStorage
├── helpers/queue/                   # queueStorage: this device's copy of the queue, native/ (documentDirectory/queue) and web/ (localStorage)
├── helpers/downloads/               # downloadStorage: native/ (documentDirectory/downloads) and web/ (Cache Storage), one interface
├── helpers/images/                  # imageSaver for images the API draws: native/ (share sheet) and web/ (a download)
├── helpers/mutations/               # useMutationPost | Put | Patch | Delete, all thin wrappers over useApiMutation
├── helpers/ui/                      # pure formatting/label functions (formatHelper, <feature>Helper), notificationHelper
├── hooks/ui/                        # useThemedStyles, useResponsive, usePagePadding, useContextMenuProps, ...
├── hooks/player/                    # song and playback actions used across screens: useToggleFavourite, useShufflePlay, useCacheStatus
├── hooks/downloads/                 # useCollectionDownload, useDownloadStatus, useDownloads, useDownloadQuality, useDownloadSync
├── interfaces/api/<feature>/        # mirror the C# DTOs: <Action>Request.ts / <Action>Dto.ts (+ its ...Item interfaces)
├── player/                          # audioEngine.ts (expo-audio playlist, web + Android), playlistWindow, playlistEdits, playerReducer
├── cache/                           # cacheManager.native.ts (expo-file-system) / cacheManager.web.ts (Cache Storage); localAudio
├── downloads/                       # downloadManager (pinned offline albums, playlists, liked songs, audiobooks, episodes), downloadedCollections, downloadedPages, spokenProgressQueue
├── cast/                            # castManager + one provider/engine per protocol: chromecast/ (native, desktop, web), sonos/, dlna/, upnp/
├── remote/                          # remoteManager (SignalR connection, device list, commands) and deviceId
├── modules/                         # local Expo modules (Kotlin): ssdp (SSDP search), cast-scan (finds Cast devices and starts a cast on one),
│                                    # android-auto (the car's media library service, player and sign-in), volume-levels (each song's
│                                    # volume in the app's player and the car's)
├── styles/<feature>Styles.ts        # StyleSheet factories per feature (Orbit naming)
├── .storybook/                      # Storybook config: main.ts, preview.tsx (theme and accent toolbar), StoryTheme
└── vitest.config.mts                # runs every story as a test in Chromium (`npm test`)
```

### Rules
- **Routes orchestrate; components render.** Queries and mutations live in the route file (or a `use<Thing>` hook in `hooks/<area>/`).
  Feature components get typed props and callbacks and never fetch.
- **Small components.** A card, a row, a modal, a toolbar = separate files. Modals are their own components.
- Props interface named `<Component>Props`, declared above the component; default export the component.
- Unused callback params are prefixed with `_` (`onPlay: (_songId: string) => void`).
- All API calls go through `apiClient` (axios). Web and Android both call the API at `app.json` `extra.ApiUrl`
  (`https://rabbitholeapi.bregan.me`); the web sends its cookies with every request (`withCredentials`). Under `__DEV__` the web
  uses `http://localhost:5070` and Android the PC running Metro (like Orbit).
  One in-flight refresh shared by concurrent 401s; force logout when refresh fails; "Can't reach Rabbithole" on 502/503/504 and on timeout.
- Queries use the `QueryKeys` enum. Mutations use the `useMutation*` hooks with query invalidation and success/error notifications.
- The pages people open first (Home, Discover, library lists, album/artist/playlist pages: `SAVED_QUERIES` in
  `helpers/api/queryPersister.ts`) are saved between starts and shown straight away while they reload. Saved data is dropped on
  sign out and whenever the build changes (`EXPO_PUBLIC_BUILD_ID`, the commit, set by the web image and the Android release), so a
  new response shape never meets old data. Never save live or per-user-session data there (the play queue, downloads in progress).
- Types in `interfaces/api/<feature>/` match the C# DTOs exactly (camelCase): one file per C# file, same name.
- Pure helpers (labels, durations, formatting) live in `helpers/ui/`, not in components.
- **Platform differences** live in `.native.ts` / `.web.ts` files behind one hook or interface. Screens never branch on `Platform.OS`.
  In `helpers/`, each folder keeps its platform code in `native/` and `web/` subfolders, typed against an interface in `interfaces/`,
  and exposes it through `index.native.ts` / `index.web.ts` / `index.d.ts` (Metro picks the platform file, TypeScript reads the
  declaration). Import the folder, e.g. `import { keychainHelper } from '@/helpers/auth'`.
- **Layout by width, not platform:** `useResponsive` picks the desktop layout (rail, queue panel, player bar) or the phone layout
  (tabs, mini player, full-screen player).
- Playback is **expo-audio** on every platform. The engine holds a small playlist (the current song, one before, three after) so the
  next song starts natively with the screen off (a Chromecast is given 20 after, `lookAhead`, so it plays on while the app sleeps;
  a song it can't play is skipped, `onTrackError`), and gives lock-screen, notification and media-key controls (Media Session on the web).
  The player context owns the queue and keeps that playlist in step with it. Background playback on Android needs a development build.
- **Volume levelling** (Settings: Off, Quiet, Normal or Loud, per device) plays songs at about the same loudness. The server knows
  each song's (LUFS): from its ReplayGain tags, else measured with ffmpeg (`SongLoudnessService`: the hourly `MeasureSongLoudness` job
  works through the library, and songs about to play are measured when `GetSongLevels` asks). The app works out each song's gain
  (`player/songGain`) and gives it to the engine with the track. `helpers/volume` applies it: turning down is the player's volume,
  turning up is Android's `LoudnessEnhancer` (`modules/volume-levels`, which changes over natively as each song starts) or Web Audio
  with a limiter (not on iPhone or iPad, where it would stop with the screen off). The car does its own (`CarVolumeLevels`). A song
  already playing never changes volume when its level arrives. Podcasts, audiobooks, host clips and casting are left alone.
- **Episodes and audiobooks are queue items too.** A podcast episode is a `SongItem` with `kind: 'Episode'` and media id `episode-<id>`
  (its podcast's cover is `podcast-<id>`); each file of an audiobook is one with `kind: 'AudiobookPart'` and media id `bookpart-<id>`
  (the book's cover is `audiobook-<id>`). They stream, cast and show their artwork through the song endpoints (audiobooks untranscoded,
  from the folder). For spoken word (`isSpokenWord`) the player doesn't scrobble or prefetch, saves the place
  (`player/spokenProgressTracker.ts`: every 15 s, on pause and when moving on, to the podcast or audiobook endpoint through
  `downloads/spokenProgressQueue`, which keeps a place that can't reach the server and sends it later), plays at the
  device's spoken-word speed (the speed button's picker, `SpeedModal`: presets, 0.05 steps or any speed typed, 0.5× to 2×), and swaps shuffle/repeat for 15 s back / 30 s forward. Navidrome's saved play queue leaves them out.
  An audiobook plays as its whole list of parts; a chapter is a part plus a start time, so a single-file book's chapters are seeks.
- **A station's host clips are queue items as well:** `kind: 'HostClip'`, media id `hostclip-<id>`, streamed through the song
  endpoints (a clip still being recorded is waited for, then stood in for by another). They aren't scrobbled, prefetched or saved
  in Navidrome's play queue (`isScrobbled`), and one that fails to play is skipped. A station's queue (source `station`, id
  `Kind:id`) is never shuffled, and `useStationRefill` adds the next batch when three items are left. Stop (in shuffle's place
  in the player, and in the Radio page's on-air bar) is `usePlayer().stop()`: it stops playing and empties the queue.
- Lint: `eslint-config-expo` flat config (as `orbit.app`), CI runs `npx expo lint -- --max-warnings 0` and `npx tsc --noEmit`.
- **Stories.** Every component in `components/` has a `<Component>.stories.tsx` beside it (Storybook with React Native Web and
  Vite); `components/storyCoverage.test.ts` fails when one is missing. One story per state worth seeing (loading, empty, failed,
  long names, spoken word, phone, ...), args built from the `interfaces/api` types, callbacks as `fn()`. `npm run storybook`
  shows them, with the theme and accent picked in the toolbar (`.storybook/StoryTheme` provides a fixed `ThemeContext`).
  `npm test` runs every story in Chromium through Vitest: a story fails if it throws, has an accessibility violation
  (`a11y: { test: 'error' }`), or its `play` steps fail. Use `play` for behaviour worth pinning down (which callback a button
  calls, what's hidden when). Find elements by role and accessible name, as a screen reader would; modals render outside the
  story, so look for them with `screen`. Locally Vitest uses Playwright's Chromium (`npx playwright install chromium`), or the
  one at `CHROMIUM_PATH`. Stories don't replace logic tests: they only see props in, pixels and callbacks out.
  - Tests run at desktop width (1200 × 900); `globals: { viewport: { value: 'phone' } }` gives the phone layout.
  - Components that read the app's contexts get them from the story world (`.storybook/world`, swapped in by the aliases in
    `.storybook/main.ts`): set `parameters.world` (player, remote, cast, downloads, route, ...) and assert on `worldActions`.
    Shared sample songs, albums, episodes, releases and so on are in `.storybook/world/sampleData.ts` (import it relatively).
  - What the accessibility checks have taught: React Native Web drops `accessibilityState` and `accessibilityValue`, so use
    `aria-selected`, `aria-checked`, `aria-pressed`, `aria-current`, `aria-busy` and `aria-valuenow` (etc.). A pressable that
    shows text takes its name from that text (put the action in `accessibilityHint`): a label that doesn't contain all the
    visible text fails. A `tablist` holds only tabs (chips are a `toolbar`), a `menuitem` sits in a `menu`, a choice in a list
    is a `radio` in a labelled `radiogroup`, and every `ModalSheet` has a `label`. Small text in `faint`, the accent on
    `raised`, or faded with opacity fails contrast: use `subtle` or the text colour, and dim artwork rather than text.
  Write single quotes, no semicolons. No `setState` inside `useEffect` to sync from props: seed state from props and remount with a `key`.

### Styling and themes
- Plain React Native `StyleSheet`, **no UI kit**.
- `styles/<feature>Styles.ts` exports a factory: `export const makeLibraryStyles = (theme: Theme) => StyleSheet.create({ ... })`.
  Components call `const styles = useThemedStyles(makeLibraryStyles)`, which memoises per theme.
- **No hex colours outside `constants/theme.ts`.** Themes: Dark (default), Light, Midnight, OLED, Slate. The accent is chosen
  separately (Red default, Orange, Pink, Teal, Blue, Green). Options: follow system light/dark; Android wallpaper colours.
- Type: Bricolage Grotesque (headings), Inter (body), JetBrains Mono (labels, times, cache status), loaded with `expo-font`.
- The design canvas linked from `docs/BRIEF.md` is the reference for layout and look.

### Shared state
- `context/authContext.tsx`: current user, `login`, `logout`. Web auth cookies are HttpOnly; the app never reads them.
- `context/themeContext.tsx`: current theme + accent, persisted per device.
- `context/playerContext.tsx`: queue, current song, position, and `usePlayer()` actions (play, pause, seek, next, previous,
  add next, add to end, reorder, clear). Delegates to `player/` and `cache/`; nothing else touches expo-audio.
- `player/queueKeeper.ts` + `hooks/player/useSavedQueue`: the queue is kept on the device (exact, podcasts and audiobooks included; the
  place every 5 s) and in Navidrome (for the car and other devices), one save at a time and in order. Android freezes JS timers off
  the screen, so nothing about saving may rely on `setTimeout` alone: progress updates drive it, and changes made in the background
  are saved at once. On start the device's copy comes back first; the server's replaces it only if it was saved later (`changedAt`)
  and nothing has been started since. A queue that's only been brought back isn't saved again until it's played.
- `downloads/downloadManager.ts`: pinned downloads of albums, playlists, the liked songs, audiobooks (every part) and single
  podcast episodes, kept on the device until removed. One module-level store (index, sequential queue, covers first; each song saved once however many downloads hold
  it), stored through `helpers/downloads` (a file index on Android, Cache Storage on the web, never preferenceStorage:
  SecureStore is too small). It belongs to the signed-in user: another user's downloads are cleared. `useDownloadSync`
  keeps downloads in step with Navidrome whenever their pages are fetched. The player only asks `cache/localAudio`
  (downloads first, then the cache ahead), so a downloaded song is never cached or streamed again.
- **Offline:** the signed-in user is remembered, and a refresh that fails for lack of a connection never signs out.
  Album, playlist and liked-songs queries start from the downloaded copy (`initialData`), and `Cover` shows downloaded art,
  so downloads open and play with no connection; "Can't reach Rabbithole" shows once per outage. Those queries also fall back
  to the downloaded copy when the request can't reach the API (`fetchOrDownloaded`, after the download index has loaded).
  Queries run whatever the browser thinks of the network (`networkMode: 'always'`) and don't retry an unreachable API.
  `helpers/api/connectionStatus` (read with `useIsOffline`) is set by `apiClient` and the browser's offline event; offline,
  Home and Library show `OfflineNotice` instead of errors, and Library's Playlists and Albums list the downloaded ones.
  The podcasts and audiobooks pages fall back the same way: a downloaded book opens from its copy, and a podcast's page offline
  lists its downloaded episodes (only the episode is kept, not the podcast). A place in an episode or audiobook that can't be
  sent is kept in the download index (`spokenProgressQueue`, so it goes with the user's downloads), shown over the server's on
  those pages (`downloads/pendingProgress`), and sent at start, when the server answers again or the browser comes back online,
  and every minute while any wait. Once the server answers again every page reloads, replacing downloaded copies.
- **Library:** on a phone the Library tab opens on Playlists (desktop: Albums). Playlists sort A–Z by default (`sortPlaylists`),
  or by recently added, recently played (Rabbithole's recent plays), most songs or longest, kept in the `playlistSort` param.
- `cast/castManager.ts`: devices and the cast session, over the providers this platform has (`cast/providers`). A connected
  provider hands the player an `AudioEngine` through `player/activeEngine.ts`; nothing else switches engines. Speakers fetch
  audio through signed cast links (`helpers/api/castLinks.ts`), never with the user's token.
- `context/remoteContext.tsx`: the user's other signed-in devices and the one being controlled, over `remote/remoteManager.ts`.
  It reports this device's state to the hub and runs commands from other devices through `usePlayer()`.
- **Android Auto** (`modules/android-auto`): a Media3 `MediaLibraryService` with its own ExoPlayer, so the car browses and plays with
  the app closed. It scrobbles and saves the play queue itself. `helpers/car` links it after sign in; `useCarHandOff` hands it the
  queue when a car connects and takes the queue back (`GetPlayQueue`) when the app is opened after the car has played.
  Whichever played last owns the queue: once the car has played, it isn't handed the phone's again (Android Auto
  reconnects mid-drive) until the phone takes it back, on opening, at start or by playing; only then does the car save its queue.
  Taking it back also empties a queue the car was handed but never played, or it would play that old one next time. When the car
  asks for something to play as it connects, it waits a moment for the phone's queue (`CarBridge.awaitHandOver`) before the saved one.

### Remote control
- One SignalR hub, `Core/Hubs/RemoteHub` at `/hubs/remote`, `[Authorize]`, thin like a controller: it calls `IRemoteControlService`
  and turns a failed `Result` into a `HubException` (`HubResultExtensions`). Each user's connections join the group `user-{id}`.
- Connected devices live in memory (`IRemoteDeviceRegistry`, singleton): one API instance. Nothing about devices is stored.
- Every change sends the whole device list (`DevicesChanged`); commands go to one connection (`Command`). A playing device's position
  is counted on in the app from when the list arrived (`stampDevices`), so devices don't report every second.
- Moving playback to another device: the source pauses, saves the play queue to Navidrome, then tells the target to resume it.

---

## Desktop (`rabbithole.desktop`)

- Thin Electron shell (main process + preload), **not** electron-react-boilerplate: the UI is the web app.
- `contextIsolation: true`, `nodeIntegration: false`, sandboxed preload. The preload exposes `window.rabbitholeDesktop` via
  `contextBridge`: what a web page can't do itself for casting (SSDP and HTTP to speakers, mDNS and Cast protocol connections)
  for Discord Rich Presence (`discord`), for its own version and updates (`updates`), and for the play controls on the window's Windows taskbar thumbnail (`taskbar`:
  `hooks/player/useTaskbarControls` sends the player's state, the main process draws the buttons and sends their presses back).
  Media keys work through the web app's Media Session. Desktop cache later.
- The main process answers only the configured server's own pages and only reaches private (home network) addresses
  (and the Discord app's local IPC pipe).
- **Discord Rich Presence** (off until turned on in Settings, shown only in the desktop app): `hooks/player/useDiscordPresence`
  sends the song (title, artist, album, a short cover link from `/api/Discord/GetPresenceCover`, start and end times) on a
  new song, a pause (clears it) or a seek. The main process (`src/main/discord`) speaks Discord's local IPC as the
  application in the `DiscordClientId` setting, holds back updates to Discord's limit (5 per 20 seconds) and reconnects
  when Discord starts. Cover links are short codes kept in memory (`IPresenceCoverStore`): Discord only takes short image
  links, and fetches them itself, so they need the API's public address.
  Multicast (SSDP, mDNS) goes out of every home network interface: Windows otherwise picks one, often a virtual adapter.
- The bridge's shapes are in `src/shared/bridgeTypes.ts` and, for the web app, `interfaces/desktop/DesktopBridge.ts`; change both together.
- First run asks for the server URL (default `https://rabbithole.bregan.me`); File > Change server (Alt shows the menu).
- Plain TypeScript compiled with `tsc` (no bundler). `npm start` builds and runs it.
- electron-builder (Windows NSIS), published to GitHub Releases, auto-updated with `electron-updater`: a check at start and
  every 4 hours, downloaded in the background, installed on quit. The bridge's `updates` gives the web app the version and
  update state, so Settings shows "Version x", Check for updates and Restart to update, and the rail shows a ready update.

---

## Docker, CI and releases

- **Two images**, both built from the repo root:
  - **`rabbitholeapi`** (`Dockerfile.api`): `dotnet/sdk` restore and `dotnet publish Rabbithole.Core`, then `dotnet/aspnet`, run as
    `$APP_UID`, expose 8080, volume `/app/Logs`. It also carries ffmpeg, yt-dlp and Deno (for YouTube downloads) in `/app/tools`,
    owned by the app user so the nightly `UpdateYtDlp` job can update yt-dlp; the YouTube folder is mounted at `/youtube`.
  - **`rabbitholeweb`** (`Dockerfile.web`): `npm ci && npx expo export -p web` in `rabbithole.app`, then `nginx-unprivileged` serving
    `dist/` on 8080 (`docker/web/nginx.conf`: every unknown path is `index.html`, hashed bundles cached forever, `index.html` never).
- Postgres is external. Ship Unraid templates (`rabbitholeapi`: port 8080, `RabbitholeConnString`, `JwtKey`, `JwtValidIssuer`,
  `JwtValidAudience`, logs path; `rabbitholeweb`: port) and a `docker-compose.example.yml` with Postgres.
- Nginx Proxy Manager in front of both: SSL. On the API, `proxy_buffering off;` (Range requests for seeking) and websockets on.
- **`ci.yml`** (PRs and pushes to main):
  - **api:** `dotnet restore` → `dotnet format --verify-no-changes` → `dotnet build -c Release` → `dotnet test`.
  - **app:** `npm ci` → `npx expo lint -- --max-warnings 0` → `npx tsc --noEmit` → `npm test` (the stories, in Chromium) →
    `npx expo export -p web` → advisory `npx expo install --check`.
  - **desktop:** `npm ci` → lint → build.
  - **images:** `docker build -f Dockerfile.api .` and `docker build -f Dockerfile.web .`
- **`PushToDocker.yml`**: build and push `ghcr.io/bregann/rabbitholeapi:latest` and `rabbitholeweb:latest` on main, built on
  GitHub's runners (also a Run workflow button).
- **`release-android.yml`**: copied from RetroTrack. Manual run with a Play track (internal/alpha/beta) on the self-hosted Windows runner;
  `versionCode` from Google Play, `expo prebuild`, upload-keystore signing, `bundleRelease`, upload to Play. Promote to production by hand.
  Package `com.bregan.rabbithole.app`. The first ever run ticks "First upload" (Play's API can't take an app's first bundle).
  Permissions the app doesn't use are removed in `app.json` (`blockedPermissions`, expo-audio `recordAudioAndroid: false`).
  When what the app stores or sends changes, update the privacy policy and the data safety notes in `docs/PLAY_STORE.md`.
- **`release-desktop.yml`**: a push to main that changes `rabbithole.desktop` (not its `.md` files) releases it, versioned by the UK
  date and the release number that day (`2026.1213.2` = the second release on 13 December 2026), tagged `desktop-v<version>`, and
  published by electron-builder to that tag's GitHub Release (`tagNamePrefix`). Don't bump `package.json`'s version; only local
  builds use it. Run it by hand to release without a change, or for a "test build" that attaches the installer to the run.
- **`expo-sdk-check.yml`**: weekly issue when the Expo SDK or its packages fall behind. Renovate leaves Expo packages alone and
  only auto-merges once CI passes.

---

## Working agreement

- **Ben makes the commits.** Don't commit or push unless he asks. Commits are authored as
  `Benjamin Regan <35966588+Bregann@users.noreply.github.com>`.
- Don't hand-write EF migrations; Ben creates them with `dotnet ef`.
- Build in vertical slices and get each one running (web and Android) before the next.

## Definition of done (every change)

1. Code sits in the right project and folder, one type per file.
2. New services and helpers have an interface and are registered in `Program.cs`.
3. New service methods have integration tests covering success and failure paths.
4. New app data has an interface in `interfaces/api`, a `QueryKeys` entry, and uses `apiClient` and the mutation hooks.
5. Expected failures are `Result`s, not exceptions.
6. No colours outside `constants/theme.ts`; platform differences only in `.native.ts` / `.web.ts` files.
7. `dotnet format`, `dotnet test`, `npx expo lint`, `npx tsc --noEmit`, `npm test` and `npx expo export -p web` all pass.
8. Every new or changed component has stories for its states, and they pass `npm test` (accessibility included).
