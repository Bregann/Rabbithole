using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Moq;
using Moq.Protected;
using Rabbithole.Domain.DTOs.AudioMuse;
using Rabbithole.Domain.DTOs.ITunes;
using Rabbithole.Domain.DTOs.Lrclib;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Podcasts;
using Rabbithole.Domain.DTOs.Remote.Responses;
using Rabbithole.Domain.DTOs.Rss;
using Rabbithole.Domain.DTOs.Slskd;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.AudioMuse;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Deezer;
using Rabbithole.Domain.Interfaces.Helpers.Http;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Interfaces.Helpers.ListenBrainz;
using Rabbithole.Domain.Interfaces.Helpers.Lrclib;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Rabbithole.Domain.Interfaces.Helpers.Processes;
using Rabbithole.Domain.Interfaces.Helpers.Remote;
using Rabbithole.Domain.Interfaces.Helpers.Settings;
using Rabbithole.Domain.Interfaces.Helpers.Slskd;
using Rabbithole.Domain.Interfaces.Helpers.YouTube;
using System.Net;
using System.Text;

namespace Rabbithole.Tests.Infrastructure
{
    /// <summary>
    /// Factory class to create common mocks used across tests
    /// </summary>
    public static class MockFactory
    {
        /// <summary>
        /// Creates a mock IEnvironmentalSettingHelper holding the given settings. Any other key throws
        /// KeyNotFoundException, like the real helper
        /// </summary>
        public static Mock<IEnvironmentalSettingHelper> CreateEnvironmentalSettingHelper(Dictionary<EnvironmentalSettingEnum, string>? settings = null)
        {
            var values = settings ?? [];
            var mock = new Mock<IEnvironmentalSettingHelper>();

            mock.Setup(x => x.GetEnvironmentalSettingValue(It.IsAny<EnvironmentalSettingEnum>()))
                .Returns((EnvironmentalSettingEnum key) => values.TryGetValue(key, out var value)
                    ? value
                    : throw new KeyNotFoundException($"Environmental setting for key '{key}' was not found."));

            return mock;
        }

        /// <summary>
        /// Creates a mock HttpMessageHandler that answers every request with the given status code
        /// </summary>
        public static Mock<HttpMessageHandler> CreateHttpMessageHandler(HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            var mock = new Mock<HttpMessageHandler>();

            mock.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(() => new HttpResponseMessage(statusCode));

            return mock;
        }

        /// <summary>
        /// Creates a mock HttpMessageHandler that answers every request with the given body, and records the requests
        /// </summary>
        public static Mock<HttpMessageHandler> CreateHttpMessageHandler(string body, string contentType = "application/json", HttpStatusCode statusCode = HttpStatusCode.OK, List<HttpRequestMessage>? requests = null)
        {
            var mock = new Mock<HttpMessageHandler>();

            mock.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .Callback<HttpRequestMessage, CancellationToken>((request, _) => requests?.Add(request))
                .ReturnsAsync(() => new HttpResponseMessage(statusCode) { Content = new StringContent(body, Encoding.UTF8, contentType) });

            return mock;
        }

        /// <summary>
        /// Creates a mock HttpMessageHandler that builds each response from the request, for binary bodies and custom headers
        /// </summary>
        public static Mock<HttpMessageHandler> CreateHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
        {
            var mock = new Mock<HttpMessageHandler>();

            mock.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync((HttpRequestMessage request, CancellationToken _) => respond(request));

            return mock;
        }

        /// <summary>A loose Navidrome client: anything not set up returns empty arrays, null objects or false</summary>
        public static Mock<INavidromeClient> CreateNavidromeClient()
        {
            return new Mock<INavidromeClient> { DefaultValue = DefaultValue.Empty };
        }

        /// <summary>An LRCLIB that knows no songs until a test sets one up</summary>
        public static Mock<ILrclibClient> CreateLrclibClient()
        {
            var mock = new Mock<ILrclibClient>();
            mock.Setup(x => x.GetLyrics(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>())).ReturnsAsync((LrclibTrack?)null);
            return mock;
        }

        /// <summary>An AudioMuse client that isn't set up: every song comes back null until a test sets one up</summary>
        public static Mock<IAudioMuseClient> CreateAudioMuseClient()
        {
            var mock = new Mock<IAudioMuseClient>();
            mock.Setup(x => x.GetSimilarTracks(It.IsAny<string>(), It.IsAny<int>())).ReturnsAsync((AudioMuseSimilarTrack[]?)null);
            return mock;
        }

        /// <summary>A loose ListenBrainz client: anything not set up returns empty arrays, null objects or false</summary>
        public static Mock<IListenBrainzClient> CreateListenBrainzClient()
        {
            return new Mock<IListenBrainzClient> { DefaultValue = DefaultValue.Empty };
        }

        /// <summary>A podcast host where every feed link is missing until a test sets one up</summary>
        public static Mock<IPodcastFeedClient> CreatePodcastFeedClient()
        {
            var mock = new Mock<IPodcastFeedClient>();
            mock.Setup(x => x.GetFeed(It.IsAny<string>())).ReturnsAsync((RssFeed?)null);
            return mock;
        }

        /// <summary>A podcast host with no audio or artwork until a test sets some up</summary>
        public static Mock<IPodcastMediaClient> CreatePodcastMediaClient()
        {
            var mock = new Mock<IPodcastMediaClient>();
            mock.Setup(x => x.GetAudio(It.IsAny<string>(), It.IsAny<string?>())).ReturnsAsync((RemoteFile?)null);
            mock.Setup(x => x.GetImage(It.IsAny<string>())).ReturnsAsync((RemoteImage?)null);
            return mock;
        }

        /// <summary>A podcast directory that finds nothing until a test sets results up; off when not enabled, like a missing setting</summary>
        public static Mock<IPodcastSearchClient> CreatePodcastSearchClient(bool enabled = true)
        {
            var mock = new Mock<IPodcastSearchClient>();
            mock.Setup(x => x.IsEnabled).Returns(enabled);
            mock.Setup(x => x.Search(It.IsAny<string>(), It.IsAny<int>())).ReturnsAsync(enabled ? [] : (ITunesPodcast[]?)null);
            return mock;
        }

        /// <summary>Hangfire's client, so tests can check what was enqueued (Enqueue is an extension over Create)</summary>
        public static Mock<IBackgroundJobClient> CreateBackgroundJobClient()
        {
            var mock = new Mock<IBackgroundJobClient>();
            mock.Setup(x => x.Create(It.IsAny<Hangfire.Common.Job>(), It.IsAny<Hangfire.States.IState>())).Returns("job-1");
            return mock;
        }

        /// <summary>The real path helper over the given audiobooks folder; a null folder is a missing setting</summary>
        public static AudiobookPathHelper CreateAudiobookPathHelper(string? rootPath)
        {
            var settings = rootPath == null ? null : new Dictionary<EnvironmentalSettingEnum, string> { [EnvironmentalSettingEnum.AudiobooksPath] = rootPath };
            return new AudiobookPathHelper(CreateEnvironmentalSettingHelper(settings).Object);
        }

        /// <summary>A loose Lidarr client: anything not set up returns empty arrays, null objects or false</summary>
        public static Mock<ILidarrClient> CreateLidarrClient(bool isConfigured = true)
        {
            var mock = new Mock<ILidarrClient> { DefaultValue = DefaultValue.Empty };
            mock.Setup(x => x.IsConfigured).Returns(isConfigured);
            return mock;
        }

        /// <summary>A loose slskd client that reports a connected, logged-in server until a test sets it up otherwise</summary>
        public static Mock<ISlskdClient> CreateSlskdClient(bool isConfigured = true)
        {
            var mock = new Mock<ISlskdClient> { DefaultValue = DefaultValue.Empty };
            mock.Setup(x => x.IsConfigured).Returns(isConfigured);
            mock.Setup(x => x.GetServerState()).ReturnsAsync(new SlskdServerState { IsConnected = true, IsLoggedIn = true, Address = "server.slsknet.org:2271" });
            return mock;
        }

        /// <summary>A loose Deezer client: anything not set up returns empty arrays, null objects or false</summary>
        public static Mock<IDeezerClient> CreateDeezerClient(bool isConfigured = true)
        {
            var mock = new Mock<IDeezerClient> { DefaultValue = DefaultValue.Empty };
            mock.Setup(x => x.IsConfigured).Returns(isConfigured);
            return mock;
        }

        /// <summary>A strict yt-dlp client: tests set up the calls they expect</summary>
        public static Mock<IYtDlpClient> CreateYtDlpClient(bool isConfigured = true)
        {
            var mock = new Mock<IYtDlpClient>();
            mock.Setup(x => x.IsConfigured).Returns(isConfigured);
            return mock;
        }

        public static Mock<IProcessRunner> CreateProcessRunner()
        {
            return new Mock<IProcessRunner>();
        }

        /// <summary>Hangfire's client, recording the jobs enqueued (Enqueue is an extension over Create)</summary>
        public static Mock<IBackgroundJobClient> CreateBackgroundJobClient(List<Job>? jobs = null)
        {
            var mock = new Mock<IBackgroundJobClient>();
            mock.Setup(x => x.Create(It.IsAny<Job>(), It.IsAny<IState>()))
                .Callback((Job job, IState _) => jobs?.Add(job))
                .Returns("job-1");
            return mock;
        }

        /// <summary>The signed-in user, with plain test credentials</summary>
        public static Mock<ICurrentUserHelper> CreateCurrentUserHelper(int userId = 1, string username = "testuser")
        {
            var mock = new Mock<ICurrentUserHelper>();
            mock.Setup(x => x.UserId).Returns(userId);
            mock.Setup(x => x.GetCredentials()).ReturnsAsync(new NavidromeCredentials { Username = username, Password = "test-password" });
            return mock;
        }

        /// <summary>Credentials for the given user ids; any other id is a user that no longer exists</summary>
        public static Mock<IUserCredentialsHelper> CreateUserCredentialsHelper(params int[] userIds)
        {
            var mock = new Mock<IUserCredentialsHelper>();
            mock.Setup(x => x.GetCredentials(It.IsAny<int>()))
                .ReturnsAsync((int userId) => userIds.Contains(userId) ? new NavidromeCredentials { Username = $"user{userId}", Password = "test-password" } : null);
            return mock;
        }

        /// <summary>A request that reached the API on the given address</summary>
        public static Mock<IRequestUrlHelper> CreateRequestUrlHelper(string baseUrl = "https://rabbitholeapi.example.com")
        {
            var mock = new Mock<IRequestUrlHelper>();
            mock.Setup(x => x.GetBaseUrl()).Returns(baseUrl);
            return mock;
        }

        public static Mock<IUserContextHelper> CreateUserContextHelper(int userId = 1, string username = "testuser")
        {
            var mock = new Mock<IUserContextHelper>();
            mock.Setup(x => x.GetUserId()).Returns(userId);
            mock.Setup(x => x.GetUsername()).Returns(username);
            return mock;
        }

        /// <summary>A reversible stand-in for Data Protection, so tests can see what was stored</summary>
        public static Mock<ICredentialProtector> CreateCredentialProtector()
        {
            var mock = new Mock<ICredentialProtector>();
            mock.Setup(x => x.Protect(It.IsAny<string>())).Returns((string password) => $"protected:{password}");
            mock.Setup(x => x.Unprotect(It.IsAny<string>())).Returns((string encrypted) => encrypted["protected:".Length..]);
            return mock;
        }

        /// <summary>A notifier that sends nothing, for checking what the remote control service sends</summary>
        public static Mock<IRemoteClientNotifier> CreateRemoteClientNotifier()
        {
            var mock = new Mock<IRemoteClientNotifier>();
            mock.Setup(x => x.SendDevices(It.IsAny<int>(), It.IsAny<GetRemoteDevicesDto>())).Returns(Task.CompletedTask);
            mock.Setup(x => x.SendCommand(It.IsAny<string>(), It.IsAny<RemoteCommandDto>())).Returns(Task.CompletedTask);
            return mock;
        }

        /// <summary>A clock stopped at the given UTC time</summary>
        public static Mock<TimeProvider> CreateTimeProvider(DateTime utcNow)
        {
            var mock = new Mock<TimeProvider>();
            mock.Setup(x => x.GetUtcNow()).Returns(new DateTimeOffset(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc)));
            return mock;
        }
    }
}
