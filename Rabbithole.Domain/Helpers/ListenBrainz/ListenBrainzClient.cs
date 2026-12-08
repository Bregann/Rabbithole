using Rabbithole.Domain.DTOs.ListenBrainz;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.ListenBrainz;
using Serilog;
using System.Net;
using System.Text.Json;

namespace Rabbithole.Domain.Helpers.ListenBrainz
{
    /// <summary>
    /// ListenBrainz's public API (https://api.listenbrainz.org/1). Errors come back as a JSON body with "code" and "error";
    /// a missing user or playlist is a 404, and stats that haven't been calculated yet are a 204 with no body.
    /// </summary>
    public class ListenBrainzClient(HttpClient httpClient) : IListenBrainzClient
    {
        private const string BaseUrl = "https://api.listenbrainz.org/1";

        private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        };

        public async Task<bool> UserExists(string username)
        {
            var response = await Get("listen-count", $"/user/{Uri.EscapeDataString(username)}/listen-count");
            return response.Found;
        }

        public async Task<ListenBrainzPlaylist[]?> GetCreatedForPlaylists(string username, int count)
        {
            var response = await Get("createdfor", $"/user/{Uri.EscapeDataString(username)}/playlists/createdfor?count={count}");

            if (!response.Found)
            {
                return null;
            }

            var list = Parse<ListenBrainzPlaylistList>("createdfor", response.Body);
            return [.. list.Playlists.Select(x => x.Playlist).OfType<ListenBrainzPlaylist>()];
        }

        public async Task<ListenBrainzPlaylist?> GetPlaylist(string playlistId)
        {
            var response = await Get("playlist", $"/playlist/{Uri.EscapeDataString(playlistId)}");
            return response.Found ? Parse<ListenBrainzPlaylistEnvelope>("playlist", response.Body).Playlist : null;
        }

        public async Task<ListenBrainzArtistStat[]?> GetTopArtists(string username, string range, int count)
        {
            var response = await Get("artist stats", $"/stats/user/{Uri.EscapeDataString(username)}/artists?range={range}&count={count}");

            if (!response.Found)
            {
                return null;
            }

            // 204: ListenBrainz hasn't calculated this user's stats yet
            if (string.IsNullOrWhiteSpace(response.Body))
            {
                return [];
            }

            return Parse<ListenBrainzArtistStatsEnvelope>("artist stats", response.Body).Payload?.Artists ?? [];
        }

        public async Task<ListenBrainzListen[]?> GetListens(string username, DateTime before, int count)
        {
            var maxTs = new DateTimeOffset(DateTime.SpecifyKind(before, DateTimeKind.Utc)).ToUnixTimeSeconds();
            var response = await Get("listens", $"/user/{Uri.EscapeDataString(username)}/listens?max_ts={maxTs}&count={count}");

            if (!response.Found)
            {
                return null;
            }

            return Parse<ListenBrainzListensEnvelope>("listens", response.Body).Payload?.Listens ?? [];
        }

        /// <summary>The body of a successful reply; Found is false for a 404</summary>
        private async Task<(bool Found, string Body)> Get(string endpoint, string path)
        {
            HttpResponseMessage response;

            try
            {
                response = await httpClient.GetAsync($"{BaseUrl}{path}");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                Log.Error(ex, $"[ListenBrainz] {endpoint} could not reach ListenBrainz");
                throw new ExternalServiceException($"Could not reach ListenBrainz ({endpoint})", ex);
            }

            using (response)
            {
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return (false, "");
                }

                var body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    Log.Warning($"[ListenBrainz] {endpoint} returned HTTP {(int)response.StatusCode}: {body}");
                    throw new ExternalServiceException($"ListenBrainz {endpoint} returned HTTP {(int)response.StatusCode}");
                }

                return (true, body);
            }
        }

        private static T Parse<T>(string endpoint, string body)
        {
            try
            {
                return JsonSerializer.Deserialize<T>(body, _jsonOptions)
                    ?? throw new ExternalServiceException($"ListenBrainz {endpoint} returned an empty response");
            }
            catch (JsonException ex)
            {
                throw new ExternalServiceException($"ListenBrainz {endpoint} returned something that isn't the expected JSON", ex);
            }
        }
    }
}
