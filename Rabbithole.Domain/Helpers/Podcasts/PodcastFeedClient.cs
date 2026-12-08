using Rabbithole.Domain.DTOs.Rss;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Serilog;
using System.Net;

namespace Rabbithole.Domain.Helpers.Podcasts
{
    /// <summary>Downloads podcast feeds. Registered with PublicNetworkHandler and a cap on the response size (see Program.cs)</summary>
    public class PodcastFeedClient(HttpClient httpClient, IPodcastFeedParser podcastFeedParser) : IPodcastFeedClient
    {
        public const string UserAgent = "Rabbithole/1.0 (self-hosted podcast player)";

        public async Task<RssFeed?> GetFeed(string feedUrl)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, feedUrl);
            request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
            request.Headers.TryAddWithoutValidation("Accept", "application/rss+xml, application/xml;q=0.9, text/xml;q=0.9, */*;q=0.5");

            string body;

            try
            {
                using var response = await httpClient.SendAsync(request);

                // Gone, moved without a redirect, or behind a login: nothing Rabbithole can subscribe to
                if ((int)response.StatusCode >= 400 && (int)response.StatusCode < 500)
                {
                    Log.Information($"[Podcasts] {feedUrl} returned HTTP {(int)response.StatusCode}");
                    return null;
                }

                if (!response.IsSuccessStatusCode)
                {
                    throw new ExternalServiceException($"{new Uri(feedUrl).Host} returned HTTP {(int)response.StatusCode}");
                }

                body = await response.Content.ReadAsStringAsync();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                Log.Warning($"[Podcasts] Could not fetch {feedUrl}: {ex.Message}");
                throw new ExternalServiceException($"Could not reach {new Uri(feedUrl).Host}", ex);
            }

            return podcastFeedParser.Parse(body);
        }
    }
}
