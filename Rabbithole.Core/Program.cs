using Hangfire;
using Hangfire.Dashboard.BasicAuthorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Rabbithole.Core;
using Rabbithole.Core.Controllers;
using Rabbithole.Core.Extensions;
using Rabbithole.Core.Hubs;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Anthropic;
using Rabbithole.Domain.Helpers.Auth;
using Rabbithole.Domain.Helpers.AudioMuse;
using Rabbithole.Domain.Helpers.Audiobooks;
using Rabbithole.Domain.Helpers.Deezer;
using Rabbithole.Domain.Helpers.Discord;
using Rabbithole.Domain.Helpers.ElevenLabs;
using Rabbithole.Domain.Helpers.Gemini;
using Rabbithole.Domain.Helpers.Http;
using Rabbithole.Domain.Helpers.Images;
using Rabbithole.Domain.Helpers.Lidarr;
using Rabbithole.Domain.Helpers.ListenBrainz;
using Rabbithole.Domain.Helpers.Loudness;
using Rabbithole.Domain.Helpers.Lrclib;
using Rabbithole.Domain.Helpers.Navidrome;
using Rabbithole.Domain.Helpers.Podcasts;
using Rabbithole.Domain.Helpers.Processes;
using Rabbithole.Domain.Helpers.ProjectMonitor;
using Rabbithole.Domain.Helpers.Remote;
using Rabbithole.Domain.Helpers.Requests;
using Rabbithole.Domain.Helpers.Settings;
using Rabbithole.Domain.Helpers.Slskd;
using Rabbithole.Domain.Helpers.Startup;
using Rabbithole.Domain.Helpers.Stations;
using Rabbithole.Domain.Helpers.WrapUp;
using Rabbithole.Domain.Helpers.YouTube;
using Rabbithole.Domain.Interfaces.Api.Audiobooks;
using Rabbithole.Domain.Interfaces.Api.Auth;
using Rabbithole.Domain.Interfaces.Api.Discord;
using Rabbithole.Domain.Interfaces.Api.Discover;
using Rabbithole.Domain.Interfaces.Api.Feedback;
using Rabbithole.Domain.Interfaces.Api.Home;
using Rabbithole.Domain.Interfaces.Api.Library;
using Rabbithole.Domain.Interfaces.Api.Lyrics;
using Rabbithole.Domain.Interfaces.Api.Player;
using Rabbithole.Domain.Interfaces.Api.Playlists;
using Rabbithole.Domain.Interfaces.Api.Podcasts;
using Rabbithole.Domain.Interfaces.Api.Radio;
using Rabbithole.Domain.Interfaces.Api.Remote;
using Rabbithole.Domain.Interfaces.Api.Requests;
using Rabbithole.Domain.Interfaces.Api.Settings;
using Rabbithole.Domain.Interfaces.Api.Stations;
using Rabbithole.Domain.Interfaces.Api.WrapUp;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.AudioMuse;
using Rabbithole.Domain.Interfaces.Helpers.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Deezer;
using Rabbithole.Domain.Interfaces.Helpers.Discord;
using Rabbithole.Domain.Interfaces.Helpers.ElevenLabs;
using Rabbithole.Domain.Interfaces.Helpers.Http;
using Rabbithole.Domain.Interfaces.Helpers.Images;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Interfaces.Helpers.ListenBrainz;
using Rabbithole.Domain.Interfaces.Helpers.Loudness;
using Rabbithole.Domain.Interfaces.Helpers.Lrclib;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Rabbithole.Domain.Interfaces.Helpers.Processes;
using Rabbithole.Domain.Interfaces.Helpers.ProjectMonitor;
using Rabbithole.Domain.Interfaces.Helpers.Remote;
using Rabbithole.Domain.Interfaces.Helpers.Requests;
using Rabbithole.Domain.Interfaces.Helpers.Settings;
using Rabbithole.Domain.Interfaces.Helpers.Slskd;
using Rabbithole.Domain.Interfaces.Helpers.Stations;
using Rabbithole.Domain.Interfaces.Helpers.WrapUp;
using Rabbithole.Domain.Interfaces.Helpers.YouTube;
using Rabbithole.Domain.Services.Audiobooks;
using Rabbithole.Domain.Services.Auth;
using Rabbithole.Domain.Services.Discord;
using Rabbithole.Domain.Services.Discover;
using Rabbithole.Domain.Services.Feedback;
using Rabbithole.Domain.Services.Home;
using Rabbithole.Domain.Services.Library;
using Rabbithole.Domain.Services.Lyrics;
using Rabbithole.Domain.Services.Player;
using Rabbithole.Domain.Services.Playlists;
using Rabbithole.Domain.Services.Podcasts;
using Rabbithole.Domain.Services.Radio;
using Rabbithole.Domain.Services.Remote;
using Rabbithole.Domain.Services.Requests;
using Rabbithole.Domain.Services.Settings;
using Rabbithole.Domain.Services.Stations;
using Rabbithole.Domain.Services.WrapUp;
using Serilog;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

#if DEBUG
using Hangfire.MemoryStorage;
using Rabbithole.Domain.MockAudioMuse;
using Rabbithole.Domain.MockDeezer;
using Rabbithole.Domain.MockLidarr;
using Rabbithole.Domain.MockListenBrainz;
using Rabbithole.Domain.MockLrclib;
using Rabbithole.Domain.MockNavidrome;
using Rabbithole.Domain.MockPodcasts;
using Rabbithole.Domain.MockSlskd;
using Rabbithole.Domain.MockStationHost;
using Rabbithole.Domain.MockYtDlp;
using Testcontainers.PostgreSql;
#else
using Hangfire.PostgreSql;
#endif

#if DEBUG
// Local settings (NAVIDROME_URL, LIDARR_URL, ...) from the nearest .env file, searching up from where the API starts.
// Its values win over launchSettings.json; .env.example lists them all
DotNetEnv.Env.TraversePath().Load();
#endif

Log.Logger = new LoggerConfiguration()
    .WriteTo.Async(x => x.File("/app/Logs/log.log", retainedFileCountLimit: 7, rollingInterval: RollingInterval.Day))
    .WriteTo.Console()
    .Enrich.WithProperty("Application", "Rabbithole-Api" + (Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development" ? "-Test" : ""))
    .WriteTo.Seq("http://192.168.1.20:5341")
    .CreateLogger();

Log.Information("Logger Setup");

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// Enums go over the wire as names ("Album", "Playlist") so the app's types read naturally
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();

// Remote control between a user's devices (RemoteHub). Enums as strings, as on the controllers
builder.Services.AddSignalR()
    .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSwaggerGen();

builder.Services.AddHttpContextAccessor();
builder.Services.AddHealthChecks();

// Add in our own helpers
builder.Services.AddSingleton<IEnvironmentalSettingHelper, EnvironmentalSettingHelper>();
builder.Services.AddSingleton<ICredentialProtector, CredentialProtector>();
builder.Services.AddScoped<IUserContextHelper, UserContextHelper>();
builder.Services.AddSingleton<ICastLinkProtector, CastLinkProtector>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IUserCredentialsHelper, UserCredentialsHelper>();
builder.Services.AddScoped<ICurrentUserHelper, CurrentUserHelper>();
builder.Services.AddScoped<ILibraryScanHelper, LibraryScanHelper>();
builder.Services.AddSingleton<ILocalNetworkAddressHelper, LocalNetworkAddressHelper>();
builder.Services.AddScoped<IRequestUrlHelper, RequestUrlHelper>();
builder.Services.AddSingleton<IPresenceCoverStore, PresenceCoverStore>();
builder.Services.AddSingleton<IAllowedOriginHelper, AllowedOriginHelper>();
// The connected devices are kept in memory, so the registry is shared by every request
builder.Services.AddSingleton<IRemoteDeviceRegistry, RemoteDeviceRegistry>();
builder.Services.AddSingleton<IRemoteClientNotifier, RemoteClientNotifier>();
builder.Services.AddSingleton<IWrapUpStatsCalculator, WrapUpStatsCalculator>();
builder.Services.AddSingleton<IFontProvider, EmbeddedFontProvider>();
builder.Services.AddSingleton<IRabbitholeLogoPainter, RabbitholeLogoPainter>();
builder.Services.AddSingleton<IWrapUpImageRenderer, WrapUpImageRenderer>();
builder.Services.AddSingleton<IImageResizeHelper, ImageResizeHelper>();
builder.Services.AddSingleton<IPodcastFeedParser, PodcastFeedParser>();
builder.Services.AddSingleton<ILocalFileStreamer, LocalFileStreamer>();
builder.Services.AddSingleton<IAudioTagReader, AudioTagReader>();
builder.Services.AddSingleton<IAudiobookPathHelper, AudiobookPathHelper>();
builder.Services.AddSingleton<IAudiobookFolderScanner, AudiobookFolderScanner>();
builder.Services.AddSingleton<IAudiobookMetadataReader, AudiobookMetadataReader>();
builder.Services.AddSingleton<IAudiobookUploadStore, AudiobookUploadStore>();
builder.Services.AddSingleton<IAudiobookUploadVerifier, AudiobookUploadVerifier>();
builder.Services.AddHttpClient<IProjectMonitorClient, ProjectMonitorClient>(c => c.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddSingleton<IReleaseScoringHelper, ReleaseScoringHelper>();
builder.Services.AddScoped<IRequestQuotaHelper, RequestQuotaHelper>();
builder.Services.AddScoped<ILidarrAddDefaultsHelper, LidarrAddDefaultsHelper>();
builder.Services.AddSingleton<IProcessRunner, ProcessRunner>();
// How loud songs are, for volume levelling
builder.Services.AddSingleton<ILoudnessMeter, FfmpegLoudnessMeter>();
builder.Services.AddSingleton<ILoudnessQueueHelper, LoudnessQueueHelper>();
// The station host: its settings, where it talks, and what it's asked to say
builder.Services.AddSingleton<IStationHostSettingsHelper, StationHostSettingsHelper>();
builder.Services.AddSingleton<IStationScheduleHelper, StationScheduleHelper>();
builder.Services.AddSingleton<IStationVoicePauseHelper, StationVoicePauseHelper>();
builder.Services.AddSingleton<IStationVoiceGateHelper, StationVoiceGateHelper>();
builder.Services.AddSingleton<IHostPromptBuilder, HostPromptBuilder>();

// Deezer lookups for the graph are kept in memory for a few hours (Deezer allows about 50 requests every 5 seconds)
builder.Services.AddMemoryCache();

// External clients: each is a typed HttpClient, mapped to its interface below
// Navidrome. Streams can run for minutes, but the timeout only covers getting the response headers
builder.Services.AddHttpClient<NavidromeClient>(c => c.Timeout = TimeSpan.FromSeconds(30));
// AudioMuse, for radio that goes by how songs sound. Optional: without the AudioMuseUrl setting radio uses Navidrome's similar songs
builder.Services.AddHttpClient<AudioMuseClient>(c => c.Timeout = TimeSpan.FromSeconds(15));
// ListenBrainz, for Discover. Its public API needs no key
builder.Services.AddHttpClient<ListenBrainzClient>(c =>
{
    c.Timeout = TimeSpan.FromSeconds(15);
    c.DefaultRequestHeaders.UserAgent.ParseAdd("Rabbithole");
});
// LRCLIB, for lyrics Navidrome doesn't have. Optional: without the LrclibUrl setting only Navidrome's lyrics are used
builder.Services.AddHttpClient<LrclibClient>(c => c.Timeout = TimeSpan.FromSeconds(10));
// Lidarr, for requests. Optional: without the LidarrUrl setting requests are hidden. The interactive search waits for
// every indexer (Soulseek searches take a while), so it gets a long timeout
builder.Services.AddHttpClient<LidarrClient>(c => c.Timeout = TimeSpan.FromSeconds(120));
// slskd, for the Soulseek connection status. Optional: without the SlskdUrl setting the status isn't shown
builder.Services.AddHttpClient<SlskdClient>(c => c.Timeout = TimeSpan.FromSeconds(10));
// Deezer, for the artist graph and previews. Optional: without the DeezerUrl setting the graph is hidden
// yt-dlp, for YouTube downloads. Not HTTP: it runs inside the container. Optional: without the YouTubeDownloadPath setting
// YouTube downloads are hidden
builder.Services.AddScoped<YtDlpClient>();
builder.Services.AddHttpClient<DeezerClient>(c =>
{
    c.Timeout = TimeSpan.FromSeconds(15);
    c.DefaultRequestHeaders.UserAgent.ParseAdd("Rabbithole");
});
// Podcasts: feeds, episode audio and artwork come from links people add, so these only reach the public internet
builder.Services.AddHttpClient<PodcastFeedClient>(c =>
{
    c.Timeout = TimeSpan.FromSeconds(30);
    c.MaxResponseContentBufferSize = 32 * 1024 * 1024;
}).ConfigurePrimaryHttpMessageHandler(PublicNetworkHandler.Create);
builder.Services.AddHttpClient<PodcastMediaClient>(c => c.Timeout = TimeSpan.FromSeconds(30)).ConfigurePrimaryHttpMessageHandler(PublicNetworkHandler.Create);
// Apple's podcast directory, for search. Optional: without the PodcastSearchUrl setting podcasts are added by their feed link
builder.Services.AddHttpClient<ITunesPodcastSearchClient>(c => c.Timeout = TimeSpan.FromSeconds(10));
// The station host's lines are written by Claude or Gemini (the StationHostWriter setting) and spoken by ElevenLabs.
// Optional: without the ElevenLabsVoiceId setting stations play without a host
builder.Services.AddHttpClient<ClaudeHostLineWriter>(c => c.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddHttpClient<GeminiHostLineWriter>(c => c.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddHttpClient<ElevenLabsClient>(c => c.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddHostLineWriter();

#if DEBUG
// With no NavidromeUrl setting the app runs against a made-up library, and the other services get mocks that know its songs
builder.Services.AddExternalClientOrMock<INavidromeClient, NavidromeClient, MockNavidromeClient>();
builder.Services.AddExternalClientOrMock<IAudioMuseClient, AudioMuseClient, MockAudioMuseClient>();
builder.Services.AddExternalClientOrMock<IListenBrainzClient, ListenBrainzClient, MockListenBrainzClient>();
builder.Services.AddExternalClientOrMock<ILrclibClient, LrclibClient, MockLrclibClient>();
// Lidarr, slskd and Deezer are optional whatever Navidrome is, so each gets its mock when its own setting is empty
builder.Services.AddExternalClientOrMock<ILidarrClient, LidarrClient, MockLidarrClient>(EnvironmentalSettingEnum.LidarrUrl);
builder.Services.AddExternalClientOrMock<ISlskdClient, SlskdClient, MockSlskdClient>(EnvironmentalSettingEnum.SlskdUrl);
builder.Services.AddExternalClientOrMock<IDeezerClient, DeezerClient, MockDeezerClient>(EnvironmentalSettingEnum.DeezerUrl);
builder.Services.AddExternalClientOrMock<IYtDlpClient, YtDlpClient, MockYtDlpClient>(EnvironmentalSettingEnum.YouTubeDownloadPath);
builder.Services.AddExternalClientOrMock<IPodcastFeedClient, PodcastFeedClient, MockPodcastFeedClient>();
builder.Services.AddExternalClientOrMock<IPodcastMediaClient, PodcastMediaClient, MockPodcastMediaClient>();
builder.Services.AddExternalClientOrMock<IPodcastSearchClient, ITunesPodcastSearchClient, MockPodcastSearchClient>();
builder.Services.AddExternalClientOrMock<IElevenLabsClient, ElevenLabsClient, MockElevenLabsClient>(EnvironmentalSettingEnum.ElevenLabsApiKey);
#else
builder.Services.AddExternalClient<INavidromeClient, NavidromeClient>();
builder.Services.AddExternalClient<IAudioMuseClient, AudioMuseClient>();
builder.Services.AddExternalClient<IListenBrainzClient, ListenBrainzClient>();
builder.Services.AddExternalClient<ILrclibClient, LrclibClient>();
builder.Services.AddExternalClient<ILidarrClient, LidarrClient>();
builder.Services.AddExternalClient<ISlskdClient, SlskdClient>();
builder.Services.AddExternalClient<IDeezerClient, DeezerClient>();
builder.Services.AddExternalClient<IYtDlpClient, YtDlpClient>();
builder.Services.AddExternalClient<IPodcastFeedClient, PodcastFeedClient>();
builder.Services.AddExternalClient<IPodcastMediaClient, PodcastMediaClient>();
builder.Services.AddExternalClient<IPodcastSearchClient, ITunesPodcastSearchClient>();
builder.Services.AddExternalClient<IElevenLabsClient, ElevenLabsClient>();
#endif

// Auth
builder.Services.AddScoped<IAuthService, AuthService>();

// Home
builder.Services.AddScoped<IHomeService, HomeService>();

// Library
builder.Services.AddScoped<ILibraryBrowseService, LibraryBrowseService>();
builder.Services.AddScoped<ILibrarySearchService, LibrarySearchService>();
builder.Services.AddScoped<ILibraryFavouritesService, LibraryFavouritesService>();
builder.Services.AddScoped<ILibraryCoverArtService, LibraryCoverArtService>();
builder.Services.AddScoped<ILibraryGenresService, LibraryGenresService>();
builder.Services.AddScoped<ILibraryYearsService, LibraryYearsService>();

// Playlists
builder.Services.AddScoped<IPlaylistsService, PlaylistsService>();
builder.Services.AddScoped<IPlaylistEditService, PlaylistEditService>();
builder.Services.AddScoped<IPlaylistSuggestionsService, PlaylistSuggestionsService>();

// Lyrics
builder.Services.AddScoped<ILyricsService, LyricsService>();

// Radio
builder.Services.AddScoped<IRadioService, RadioService>();
builder.Services.AddScoped<ISimilarSongsService, SimilarSongsService>();
builder.Services.AddScoped<IRadioSongFilterService, RadioSongFilterService>();

// Stations: shuffles of the library, a playlist, a genre or a decade with a host talking between the songs
builder.Services.AddScoped<IStationsService, StationsService>();
builder.Services.AddScoped<IStationSongsService, StationSongsService>();
builder.Services.AddScoped<IStationClipService, StationClipService>();
builder.Services.AddScoped<IStationClipGenerationService, StationClipGenerationService>();
builder.Services.AddScoped<IStationVoiceService, StationVoiceService>();
builder.Services.AddScoped<IStationClipMediaService, StationClipMediaService>();

// Player
builder.Services.AddScoped<IPlayerStreamService, PlayerStreamService>();
builder.Services.AddScoped<IPlayerScrobbleService, PlayerScrobbleService>();
builder.Services.AddScoped<IRecentPlaysService, RecentPlaysService>();
builder.Services.AddScoped<IPlayQueueService, PlayQueueService>();
builder.Services.AddScoped<IPlayerCastLinkService, PlayerCastLinkService>();
builder.Services.AddScoped<IPlayerCastStreamService, PlayerCastStreamService>();
builder.Services.AddScoped<ISongLevelsService, SongLevelsService>();
builder.Services.AddScoped<ISongLoudnessService, SongLoudnessService>();

// Discover
builder.Services.AddScoped<IDiscoverService, DiscoverService>();
builder.Services.AddScoped<IMadeForYouService, MadeForYouService>();
builder.Services.AddScoped<ILibraryMatchService, LibraryMatchService>();
builder.Services.AddScoped<IDiscoverFeaturesService, DiscoverFeaturesService>();
builder.Services.AddScoped<IArtistGraphService, ArtistGraphService>();
builder.Services.AddScoped<IArtistPreviewService, ArtistPreviewService>();

// Requests
builder.Services.AddScoped<IRequestSearchService, RequestSearchService>();
builder.Services.AddScoped<IRequestCreateService, RequestCreateService>();
builder.Services.AddScoped<IRequestArtistService, RequestArtistService>();
builder.Services.AddScoped<IRequestListService, RequestListService>();
builder.Services.AddScoped<IRequestStatusService, RequestStatusService>();
builder.Services.AddScoped<IReleaseSearchService, ReleaseSearchService>();
builder.Services.AddScoped<ISoulseekStatusService, SoulseekStatusService>();
builder.Services.AddScoped<IYouTubeRequestService, YouTubeRequestService>();
builder.Services.AddScoped<IYouTubeDownloadService, YouTubeDownloadService>();

// Feedback ("Not for me")
builder.Services.AddScoped<IFeedbackService, FeedbackService>();
builder.Services.AddScoped<IBlocklistService, BlocklistService>();

// Podcasts
builder.Services.AddScoped<IPodcastFeedSyncService, PodcastFeedSyncService>();
builder.Services.AddScoped<IPodcastSubscriptionService, PodcastSubscriptionService>();
builder.Services.AddScoped<IPodcastBrowseService, PodcastBrowseService>();
builder.Services.AddScoped<IPodcastSearchService, PodcastSearchService>();
builder.Services.AddScoped<IPodcastProgressService, PodcastProgressService>();
builder.Services.AddScoped<IPodcastRefreshService, PodcastRefreshService>();
builder.Services.AddScoped<IPodcastMediaService, PodcastMediaService>();

// Audiobooks: read from the folder in the AudiobooksPath setting
builder.Services.AddScoped<IAudiobookScanService, AudiobookScanService>();
builder.Services.AddScoped<IAudiobookBrowseService, AudiobookBrowseService>();
builder.Services.AddScoped<IAudiobookProgressService, AudiobookProgressService>();
builder.Services.AddScoped<IAudiobookMediaService, AudiobookMediaService>();
// Uploads go into the same folder, which then has to be mounted read-write
builder.Services.AddScoped<IAudiobookUploadService, AudiobookUploadService>();
builder.Services.AddScoped<IAudiobookUploadCompleteService, AudiobookUploadCompleteService>();
builder.Services.AddScoped<IAudiobookUploadCleanupService, AudiobookUploadCleanupService>();

// Settings
builder.Services.AddScoped<IAccountSettingsService, AccountSettingsService>();

// Remote
builder.Services.AddScoped<IRemoteControlService, RemoteControlService>();

// Wrap-up: the listen history, its ListenBrainz import job and the year's stats
builder.Services.AddScoped<IListenHistoryService, ListenHistoryService>();
builder.Services.AddScoped<IListenImportService, ListenImportService>();
builder.Services.AddScoped<IWrapUpLibraryService, WrapUpLibraryService>();
builder.Services.AddScoped<IWrapUpService, WrapUpService>();
builder.Services.AddScoped<IWrapUpPlaylistService, WrapUpPlaylistService>();
builder.Services.AddScoped<IWrapUpImageService, WrapUpImageService>();

// Discord, for the desktop app showing what's playing
builder.Services.AddScoped<IDiscordPresenceService, DiscordPresenceService>();
builder.Services.AddScoped<IDiscordCoverService, DiscordCoverService>();

// Encrypts the stored Navidrome passwords. Keys live in Postgres so they survive container rebuilds
builder.Services.AddDataProtection()
    .SetApplicationName("Rabbithole")
    .PersistKeysToDbContext<AppDbContext>();

// Add in the auth
builder.Services.AddAuthorization();

// Expected failures come back from the services as Results, so only unhandled exceptions reach
// the exception handler. ProblemDetails turns those into a generic 500 with no internals exposed
builder.Services.AddProblemDetails();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = Environment.GetEnvironmentVariable("JwtValidIssuer"),
            ValidAudience = Environment.GetEnvironmentVariable("JwtValidAudience"),
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Environment.GetEnvironmentVariable("JwtKey")!))
        };

        // Android and desktop send "Authorization: Bearer"; the web sends its HttpOnly cookie.
        // Android's native player can't send headers with a playlist's audio, the lock-screen artwork or a preview, so
        // those endpoints also take the token from the query string. So does the remote control hub (see below)
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (string.IsNullOrEmpty(context.Token) && context.Request.Cookies.TryGetValue(AuthController.AccessTokenCookie, out var cookieToken))
                {
                    context.Token = cookieToken;
                }

                // Native players and WebSockets can't send headers: the stream, cover art, previews and the remote control
                // hub take the token from the query string instead
                if (string.IsNullOrEmpty(context.Token)
                    && (context.Request.Path.StartsWithSegments("/api/Player/Stream")
                        || context.Request.Path.StartsWithSegments("/api/Library/GetCoverArt")
                        || context.Request.Path.StartsWithSegments("/api/Graph/GetPreview")
                        || context.Request.Path.StartsWithSegments(RemoteHub.Path))
                    && context.Request.Query.TryGetValue("access_token", out var queryToken))
                {
                    context.Token = queryToken;
                }

                return Task.CompletedTask;
            }
        };
    });

// Rabbithole sits behind Nginx Proxy Manager, so the client IP and scheme come from its forwarded headers.
// The proxy's address isn't fixed (Docker network), so trust whichever proxy forwards the request
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Sign-in checks the password against Navidrome, so limit attempts per client IP to stop
// Rabbithole being used to guess Navidrome passwords
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(RateLimitPolicies.Login, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(5),
            QueueLimit = 0
        }));
});

// The web app is served from its own address (its own container) and calls this API on another, so it needs CORS
// with cookies. The allowed origins come from the WebAppUrl setting (see AllowedOriginHelper); the policy is applied
// in the pipeline once the settings have loaded
builder.Services.AddCors();

#if DEBUG
GlobalConfiguration.Configuration.UseMemoryStorage();

var postgresContainer = new PostgreSqlBuilder("postgres:16")
    .WithDatabase("rabbitholecontainer")
    .WithUsername("testuser")
    .WithPassword("testpass")
    .WithPortBinding(5432, true)
    .Build();

await postgresContainer.StartAsync();

var connectionString = postgresContainer.GetConnectionString();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseLazyLoadingProxies()
           .UseNpgsql(connectionString));

builder.Services.AddHangfire(configuration => configuration
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UseMemoryStorage()
        );

#else
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseLazyLoadingProxies()
           .UseNpgsql(Environment.GetEnvironmentVariable("RabbitholeConnString")));

GlobalConfiguration.Configuration.UsePostgreSqlStorage(c => c.UseNpgsqlConnection(Environment.GetEnvironmentVariable("RabbitholeConnString")));

builder.Services.AddHangfire(configuration => configuration
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UsePostgreSqlStorage(c => c.UseNpgsqlConnection(Environment.GetEnvironmentVariable("RabbitholeConnString")))
        );
#endif

// hangfire
builder.Services.AddHangfireServer(options => options.SchedulePollingInterval = TimeSpan.FromSeconds(10));

var app = builder.Build();

app.UseForwardedHeaders();

#if DEBUG

// Seed the database
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetService<AppDbContext>();

    if (dbContext == null)
    {
        throw new Exception("DbContext is null");
    }

    // protection to only run when the connection string is to the test container
    var dbConnectionString = dbContext.Database.GetConnectionString();
    if (!string.IsNullOrEmpty(dbConnectionString) &&
        (dbConnectionString.Contains("127.0.0.1") ||
        dbConnectionString.Contains("rabbitholecontainer")))
    {
        dbContext.Database.EnsureDeleted();
        dbContext.Database.EnsureCreated();

        await DatabaseSeedHelper.SeedDatabase(dbContext);
    }
}
#else
// Apply any pending migrations. The environmental settings are added to the database by hand
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
}
#endif

var environmentalSettingHelper = app.Services.GetService<IEnvironmentalSettingHelper>()!;
await environmentalSettingHelper.LoadEnvironmentalSettings();

// Fail at startup, not on every browser request, when the web app's address isn't set
var allowedOriginHelper = app.Services.GetRequiredService<IAllowedOriginHelper>();
allowedOriginHelper.EnsureConfigured();

app.UseCors(policy => policy
    .SetIsOriginAllowed(allowedOriginHelper.IsAllowedOrigin)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials());

#if DEBUG
if (string.IsNullOrWhiteSpace(environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.NavidromeUrl)))
{
    Log.Warning("[Navidrome] Using the mock library. Set NAVIDROME_URL to use a real Navidrome");
}

if (string.IsNullOrWhiteSpace(environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.LidarrUrl)))
{
    Log.Warning("[Lidarr] Using the mock Lidarr. Set LIDARR_URL and LIDARR_API_KEY to use a real one");
}

if (string.IsNullOrWhiteSpace(environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.SlskdUrl)))
{
    Log.Warning("[Slskd] Using the mock slskd, which drops its connection every minute. Set SLSKD_URL and SLSKD_API_KEY to use a real one");
}

if (string.IsNullOrWhiteSpace(environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.DeezerUrl)))
{
    Log.Warning("[Deezer] Using the mock Deezer. Set DEEZER_URL (https://api.deezer.com) to use the real one");
}

if (string.IsNullOrWhiteSpace(environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.YouTubeDownloadPath)))
{
    Log.Warning("[YouTube] Using the mock yt-dlp. Set YOUTUBE_DOWNLOAD_PATH to download with a real one");
}
#endif

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

#if DEBUG
// Not exposed in production, there's no reason to publish a map of every endpoint
app.UseSwagger();
app.UseSwaggerUI();
#else
app.UseHsts();
#endif

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<RemoteHub>(RemoteHub.Path);
app.MapHealthChecks("/health");

var auth = new[] { new BasicAuthAuthorizationFilter(new BasicAuthAuthorizationFilterOptions
{
    RequireSsl = false,
    SslRedirect = false,
    LoginCaseSensitive = true,
    Users = new []
    {
        new BasicAuthAuthorizationUser
        {
            Login = environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.HangfireUsername),
            PasswordClear = environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.HangfirePassword)
        }
    }
})};

app.MapHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = auth
}, JobStorage.Current);

#if !DEBUG
HangfireJobSetup.SetupRecurringJobs();
#endif

// Pick up books added while the API was down (quick when nothing changed)
BackgroundJob.Enqueue<IAudiobookScanService>(service => service.ScanLibrary());

app.Run();
