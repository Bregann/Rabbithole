using Rabbithole.Domain.DTOs.Podcasts;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Http;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Serilog;
using System.Net;

namespace Rabbithole.Domain.Helpers.Podcasts
{
    /// <summary>
    /// Episode audio and artwork from the podcast's host. The app plays episodes through the API like songs, so casting,
    /// caching and the Android player's token all work the same. Registered with PublicNetworkHandler (see Program.cs)
    /// </summary>
    public class PodcastMediaClient(HttpClient httpClient) : IPodcastMediaClient
    {
        /// <summary>Artwork bigger than this isn't worth fetching just to shrink it</summary>
        private const long MaxImageBytes = 20 * 1024 * 1024;

        public async Task<RemoteFile?> GetAudio(string url, string? range)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.TryAddWithoutValidation("User-Agent", PodcastFeedClient.UserAgent);

            if (range != null)
            {
                request.Headers.TryAddWithoutValidation("Range", range);
            }

            var response = await Send(request, HttpCompletionOption.ResponseHeadersRead);

            if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
            {
                response.Dispose();
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                response.Dispose();
                throw new ExternalServiceException($"{request.RequestUri!.Host} returned HTTP {(int)response.StatusCode} for an episode");
            }

            return new RemoteFile
            {
                Content = new ResponseOwningStream(await response.Content.ReadAsStreamAsync(), response),
                ContentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream",
                ContentLength = response.Content.Headers.ContentLength,
                ContentRange = response.Content.Headers.ContentRange?.ToString(),
                IsPartial = response.StatusCode == HttpStatusCode.PartialContent,
                AcceptsRanges = response.Headers.AcceptRanges.Contains("bytes")
            };
        }

        public async Task<RemoteImage?> GetImage(string url)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.TryAddWithoutValidation("User-Agent", PodcastFeedClient.UserAgent);

            using var response = await Send(request, HttpCompletionOption.ResponseHeadersRead);

            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > MaxImageBytes)
            {
                Log.Information($"[Podcasts] Skipped the artwork at {url}: HTTP {(int)response.StatusCode}, {response.Content.Headers.ContentLength} bytes");
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync();
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;

            while ((read = await stream.ReadAsync(chunk)) > 0)
            {
                if (buffer.Length + read > MaxImageBytes)
                {
                    return null;
                }

                buffer.Write(chunk, 0, read);
            }

            return new RemoteImage { Data = buffer.ToArray(), ContentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream" };
        }

        private async Task<HttpResponseMessage> Send(HttpRequestMessage request, HttpCompletionOption completionOption)
        {
            try
            {
                return await httpClient.SendAsync(request, completionOption);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                Log.Warning($"[Podcasts] Could not reach {request.RequestUri?.Host}: {ex.Message}");
                throw new ExternalServiceException($"Could not reach {request.RequestUri?.Host}", ex);
            }
        }
    }
}
