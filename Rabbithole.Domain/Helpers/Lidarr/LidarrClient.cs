using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Interfaces.Helpers.Settings;
using Serilog;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rabbithole.Domain.Helpers.Lidarr
{
    /// <summary>
    /// Lidarr's v1 API. Does nothing until the LidarrUrl and LidarrApiKey settings are added. Lidarr answers a missing
    /// resource with 404 and a validation failure with 400 and a list of errors; the interactive search can take a minute,
    /// as it waits for every indexer.
    /// </summary>
    public class LidarrClient(HttpClient httpClient, IEnvironmentalSettingHelper environmentalSettingHelper) : ILidarrClient
    {
        private const int QueuePageSize = 500;

        private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(GetSetting(EnvironmentalSettingEnum.LidarrUrl))
            && !string.IsNullOrWhiteSpace(GetSetting(EnvironmentalSettingEnum.LidarrApiKey));

        public string? GetArtistPageUrl(string foreignArtistId)
        {
            var baseUrl = GetSetting(EnvironmentalSettingEnum.LidarrUrl);
            return string.IsNullOrWhiteSpace(baseUrl) ? null : $"{baseUrl.TrimEnd('/')}/artist/{Uri.EscapeDataString(foreignArtistId)}";
        }

        public async Task<LidarrArtist[]> LookupArtists(string term)
        {
            return await Get<LidarrArtist[]>("artist lookup", $"/api/v1/artist/lookup?term={Uri.EscapeDataString(term)}") ?? [];
        }

        public async Task<LidarrAlbum[]> LookupAlbums(string term)
        {
            return await Get<LidarrAlbum[]>("album lookup", $"/api/v1/album/lookup?term={Uri.EscapeDataString(term)}") ?? [];
        }

        public Task<LidarrArtist?> GetArtist(int artistId)
        {
            return Get<LidarrArtist>("artist", $"/api/v1/artist/{artistId}");
        }

        public async Task<LidarrArtist?> GetArtistByForeignId(string foreignArtistId)
        {
            // Lidarr reads mbId as a Guid and rejects anything else with a 400
            if (!Guid.TryParse(foreignArtistId, out var mbid))
            {
                return null;
            }

            var artists = await Get<LidarrArtist[]>("artist", $"/api/v1/artist?mbId={mbid}") ?? [];
            return artists.FirstOrDefault(x => string.Equals(x.ForeignArtistId, foreignArtistId, StringComparison.OrdinalIgnoreCase));
        }

        public async Task<LidarrAlbum?> GetAlbumByForeignId(string foreignAlbumId)
        {
            var albums = await Get<LidarrAlbum[]>("album", $"/api/v1/album?foreignAlbumId={Uri.EscapeDataString(foreignAlbumId)}") ?? [];
            return albums.FirstOrDefault(x => string.Equals(x.ForeignAlbumId, foreignAlbumId, StringComparison.OrdinalIgnoreCase));
        }

        public async Task<LidarrAlbum[]> GetAlbums(int[] albumIds)
        {
            if (albumIds.Length == 0)
            {
                return [];
            }

            var query = string.Join("&", albumIds.Distinct().Select(x => $"albumIds={x}"));
            var albums = await Get<LidarrAlbum[]>("album", $"/api/v1/album?{query}") ?? [];

            // Without any ids Lidarr would return every album, so only keep the ones asked for
            return [.. albums.Where(x => albumIds.Contains(x.Id))];
        }

        public async Task<LidarrArtist> AddArtist(LidarrArtist artist)
        {
            return await Send<LidarrArtist>("add artist", HttpMethod.Post, "/api/v1/artist", artist)
                ?? throw new ExternalServiceException("Lidarr add artist returned an empty response");
        }

        public async Task<LidarrAlbum[]> GetArtistAlbums(int artistId)
        {
            return await Get<LidarrAlbum[]>("artist albums", $"/api/v1/album?artistId={artistId}") ?? [];
        }

        public async Task<LidarrAlbum> AddAlbum(LidarrAlbum album)
        {
            return await Send<LidarrAlbum>("add album", HttpMethod.Post, "/api/v1/album", album)
                ?? throw new ExternalServiceException("Lidarr add album returned an empty response");
        }

        public async Task SetAlbumsMonitored(int[] albumIds, bool monitored)
        {
            await Send<JsonElement?>("monitor albums", HttpMethod.Put, "/api/v1/album/monitor", new LidarrAlbumsMonitored { AlbumIds = albumIds, Monitored = monitored });
        }

        public async Task SetArtistMonitored(int artistId, bool monitored, string? monitorNewItems)
        {
            await Send<JsonElement?>("monitor artist", HttpMethod.Put, "/api/v1/artist/editor", new LidarrArtistEditor
            {
                ArtistIds = [artistId],
                Monitored = monitored,
                MonitorNewItems = monitorNewItems
            });
        }

        public async Task SearchAlbums(int[] albumIds)
        {
            await Send<JsonElement?>("album search", HttpMethod.Post, "/api/v1/command", new LidarrCommand { Name = "AlbumSearch", AlbumIds = albumIds });
        }

        public async Task<LidarrRelease[]> GetReleases(int albumId)
        {
            return await Get<LidarrRelease[]>("release search", $"/api/v1/release?albumId={albumId}") ?? [];
        }

        public async Task<bool> GrabRelease(string guid, int indexerId)
        {
            var (status, body) = await Exchange("grab release", HttpMethod.Post, "/api/v1/release", new LidarrGrabRequest { Guid = guid, IndexerId = indexerId });

            // Lidarr keeps search results for 30 minutes; after that it can't find the release to send
            if (status == HttpStatusCode.NotFound)
            {
                Log.Warning($"[Lidarr] grab release: {body}");
                return false;
            }

            EnsureSuccess("grab release", status, body);
            return true;
        }

        public async Task<LidarrQueueRecord[]> GetQueue()
        {
            var page = await Get<LidarrQueuePage>("queue", $"/api/v1/queue?page=1&pageSize={QueuePageSize}&includeUnknownArtistItems=false");
            return page?.Records ?? [];
        }

        public async Task<LidarrHistoryRecord[]> GetAlbumHistory(int artistId, int albumId)
        {
            var history = await Get<LidarrHistoryRecord[]>("history", $"/api/v1/history/artist?artistId={artistId}&albumId={albumId}") ?? [];
            return [.. history.Where(x => x.AlbumId == albumId).OrderByDescending(x => x.Date)];
        }

        public async Task<LidarrRootFolder[]> GetRootFolders()
        {
            return await Get<LidarrRootFolder[]>("root folders", "/api/v1/rootfolder") ?? [];
        }

        public async Task<LidarrProfile[]> GetQualityProfiles()
        {
            return await Get<LidarrProfile[]>("quality profiles", "/api/v1/qualityprofile") ?? [];
        }

        public async Task<LidarrProfile[]> GetMetadataProfiles()
        {
            return await Get<LidarrProfile[]>("metadata profiles", "/api/v1/metadataprofile") ?? [];
        }

        /// <summary>The reply as T, or null for a 404</summary>
        private async Task<T?> Get<T>(string endpoint, string path)
        {
            var (status, body) = await Exchange(endpoint, HttpMethod.Get, path, null);

            if (status == HttpStatusCode.NotFound)
            {
                return default;
            }

            EnsureSuccess(endpoint, status, body);
            return Parse<T>(endpoint, body);
        }

        private async Task<T?> Send<T>(string endpoint, HttpMethod method, string path, object body)
        {
            var (status, responseBody) = await Exchange(endpoint, method, path, body);
            EnsureSuccess(endpoint, status, responseBody);

            return string.IsNullOrWhiteSpace(responseBody) ? default : Parse<T>(endpoint, responseBody);
        }

        private async Task<(HttpStatusCode Status, string Body)> Exchange(string endpoint, HttpMethod method, string path, object? body)
        {
            var baseUrl = GetSetting(EnvironmentalSettingEnum.LidarrUrl);

            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new InvalidOperationException("Lidarr isn't set up: add the LidarrUrl and LidarrApiKey settings");
            }

            using var request = new HttpRequestMessage(method, $"{baseUrl.TrimEnd('/')}{path}");
            request.Headers.Add("X-Api-Key", GetSetting(EnvironmentalSettingEnum.LidarrApiKey) ?? "");

            if (body != null)
            {
                request.Content = new StringContent(JsonSerializer.Serialize(body, _jsonOptions), Encoding.UTF8, "application/json");
            }

            try
            {
                using var response = await httpClient.SendAsync(request);
                return (response.StatusCode, await response.Content.ReadAsStringAsync());
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                Log.Error(ex, $"[Lidarr] {endpoint} could not reach Lidarr");
                throw new ExternalServiceException($"Could not reach Lidarr ({endpoint})", ex);
            }
        }

        private static void EnsureSuccess(string endpoint, HttpStatusCode status, string body)
        {
            if ((int)status is >= 200 and < 300)
            {
                return;
            }

            // A 400 carries Lidarr's validation errors, which say what it didn't like
            Log.Warning($"[Lidarr] {endpoint} returned HTTP {(int)status}: {body}");
            throw new ExternalServiceException(status == HttpStatusCode.Unauthorized
                ? $"Lidarr refused the API key ({endpoint})"
                : $"Lidarr {endpoint} returned HTTP {(int)status}");
        }

        private static T Parse<T>(string endpoint, string body)
        {
            try
            {
                return JsonSerializer.Deserialize<T>(body, _jsonOptions)
                    ?? throw new ExternalServiceException($"Lidarr {endpoint} returned an empty response");
            }
            catch (JsonException ex)
            {
                throw new ExternalServiceException($"Lidarr {endpoint} returned something that isn't the expected JSON", ex);
            }
        }

        /// <summary>Lidarr is optional, so its settings may not be in the table at all</summary>
        private string? GetSetting(EnvironmentalSettingEnum key)
        {
            try
            {
                return environmentalSettingHelper.GetEnvironmentalSettingValue(key);
            }
            catch (KeyNotFoundException)
            {
                return null;
            }
        }
    }
}
