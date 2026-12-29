using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Http;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Settings;
using Serilog;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Rabbithole.Domain.Helpers.Navidrome
{
    /// <summary>
    /// Navidrome's Subsonic API. Every call signs in as the user with token auth: t = md5(password + salt), s = salt.
    /// </summary>
    public class NavidromeClient(HttpClient httpClient, IEnvironmentalSettingHelper environmentalSettingHelper) : INavidromeClient
    {
        private const string ApiVersion = "1.16.1";
        private const string ClientName = "rabbithole";

        private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

        public async Task<bool> Ping(NavidromeCredentials credentials)
        {
            var response = await GetJson("ping", credentials, []);

            if (response.IsOk)
            {
                return true;
            }

            if (response.Error?.Code == NavidromeErrorCodes.WrongCredentials)
            {
                return false;
            }

            throw Failed("ping", response);
        }

        public async Task<NavidromeScanStatus> GetScanStatus(NavidromeCredentials credentials)
        {
            var response = await GetOk("getScanStatus", credentials, []);
            return response.ScanStatus ?? new NavidromeScanStatus();
        }

        public async Task<bool> StartScan(NavidromeCredentials credentials)
        {
            var response = await GetJson("startScan", credentials, []);

            if (response.IsOk)
            {
                return true;
            }

            return response.Error?.Code == NavidromeErrorCodes.NotAllowed ? false : throw Failed("startScan", response);
        }

        public async Task<NavidromeAlbum[]> GetAlbumList(NavidromeCredentials credentials, string type, int size, int offset)
        {
            var response = await GetOk("getAlbumList2", credentials, [("type", type), ("size", size.ToString()), ("offset", offset.ToString())]);
            return response.AlbumList2?.Album ?? [];
        }

        public async Task<NavidromeAlbum[]> GetAlbumsByGenre(NavidromeCredentials credentials, string genre, int size, int offset)
        {
            var response = await GetOk("getAlbumList2", credentials,
            [
                ("type", NavidromeAlbumListType.ByGenre),
                ("genre", genre),
                ("size", size.ToString()),
                ("offset", offset.ToString())
            ]);

            return response.AlbumList2?.Album ?? [];
        }

        public async Task<NavidromeAlbum[]> GetAlbumsByYear(NavidromeCredentials credentials, int fromYear, int toYear, int size, int offset)
        {
            var response = await GetOk("getAlbumList2", credentials,
            [
                ("type", NavidromeAlbumListType.ByYear),
                ("fromYear", fromYear.ToString()),
                ("toYear", toYear.ToString()),
                ("size", size.ToString()),
                ("offset", offset.ToString())
            ]);

            return response.AlbumList2?.Album ?? [];
        }

        public async Task<NavidromeGenre[]> GetGenres(NavidromeCredentials credentials)
        {
            var response = await GetOk("getGenres", credentials, []);
            return response.Genres?.Genre ?? [];
        }

        public async Task<NavidromeSong[]> GetSongsByGenre(NavidromeCredentials credentials, string genre, int count, int offset)
        {
            var response = await GetOk("getSongsByGenre", credentials, [("genre", genre), ("count", count.ToString()), ("offset", offset.ToString())]);
            return response.SongsByGenre?.Song ?? [];
        }

        public async Task<NavidromeAlbum?> GetAlbum(NavidromeCredentials credentials, string albumId)
        {
            var response = await GetOkOrNotFound("getAlbum", credentials, [("id", albumId)]);
            return response?.Album;
        }

        public async Task<NavidromeArtist[]> GetArtists(NavidromeCredentials credentials)
        {
            var response = await GetOk("getArtists", credentials, []);
            return response.Artists?.Index.SelectMany(x => x.Artist).ToArray() ?? [];
        }

        public async Task<NavidromeArtist?> GetArtist(NavidromeCredentials credentials, string artistId)
        {
            var response = await GetOkOrNotFound("getArtist", credentials, [("id", artistId)]);
            return response?.Artist;
        }

        public async Task<NavidromeSong[]> GetRandomSongs(NavidromeCredentials credentials, int size)
        {
            var response = await GetOk("getRandomSongs", credentials, [("size", size.ToString())]);
            return response.RandomSongs?.Song ?? [];
        }

        public async Task<NavidromeSong[]> GetRandomSongs(NavidromeCredentials credentials, int size, string? genre, int? fromYear, int? toYear)
        {
            List<(string, string)> parameters = [("size", size.ToString())];

            if (genre != null)
            {
                parameters.Add(("genre", genre));
            }

            if (fromYear != null)
            {
                parameters.Add(("fromYear", fromYear.Value.ToString()));
            }

            if (toYear != null)
            {
                parameters.Add(("toYear", toYear.Value.ToString()));
            }

            var response = await GetOk("getRandomSongs", credentials, [.. parameters]);
            return response.RandomSongs?.Song ?? [];
        }

        public async Task<NavidromeSong?> GetSong(NavidromeCredentials credentials, string songId)
        {
            var response = await GetOkOrNotFound("getSong", credentials, [("id", songId)]);
            return response?.Song;
        }

        public async Task<NavidromeStructuredLyrics[]?> GetLyrics(NavidromeCredentials credentials, string songId)
        {
            var response = await GetOkOrNotFound("getLyricsBySongId", credentials, [("id", songId)]);
            return response == null ? null : response.LyricsList?.StructuredLyrics ?? [];
        }

        public async Task<NavidromeSong[]> GetSimilarSongs(NavidromeCredentials credentials, string id, int count)
        {
            var response = await GetOkOrNotFound("getSimilarSongs2", credentials, [("id", id), ("count", count.ToString())]);
            return response?.SimilarSongs2?.Song ?? [];
        }

        public async Task<NavidromeSearchResult> GetStarred(NavidromeCredentials credentials)
        {
            var response = await GetOk("getStarred2", credentials, []);
            return response.Starred2 ?? new NavidromeSearchResult();
        }

        public async Task<NavidromeSearchResult> Search(NavidromeCredentials credentials, string query, int artistCount, int albumCount, int songCount)
        {
            var response = await GetOk("search3", credentials,
            [
                ("query", query),
                ("artistCount", artistCount.ToString()),
                ("albumCount", albumCount.ToString()),
                ("songCount", songCount.ToString())
            ]);

            return response.SearchResult3 ?? new NavidromeSearchResult();
        }

        public async Task<NavidromeSong[]> GetSongs(NavidromeCredentials credentials, int count, int offset)
        {
            // Navidrome takes a search for nothing (a pair of quotes) as everything
            var response = await GetOk("search3", credentials,
            [
                ("query", "\"\""),
                ("artistCount", "0"),
                ("albumCount", "0"),
                ("songCount", count.ToString()),
                ("songOffset", offset.ToString())
            ]);

            return response.SearchResult3?.Song ?? [];
        }

        public async Task<bool> SetStarred(NavidromeCredentials credentials, string id, bool starred)
        {
            var response = await GetOkOrNotFound(starred ? "star" : "unstar", credentials, [("id", id)]);
            return response != null;
        }

        public async Task<NavidromePlaylist[]> GetPlaylists(NavidromeCredentials credentials)
        {
            var response = await GetOk("getPlaylists", credentials, []);
            return response.Playlists?.Playlist ?? [];
        }

        public async Task<NavidromePlaylist?> GetPlaylist(NavidromeCredentials credentials, string playlistId)
        {
            var response = await GetOkOrNotFound("getPlaylist", credentials, [("id", playlistId)]);
            return response?.Playlist;
        }

        public async Task<NavidromePlaylist?> CreatePlaylist(NavidromeCredentials credentials, string name, string[] songIds)
        {
            var response = await GetOk("createPlaylist", credentials, [("name", name), .. songIds.Select(id => ("songId", id))]);
            return response.Playlist;
        }

        public async Task<bool> ReplacePlaylistSongs(NavidromeCredentials credentials, string playlistId, string[] songIds)
        {
            var response = await GetOkOrNotFound("createPlaylist", credentials, [("playlistId", playlistId), .. songIds.Select(id => ("songId", id))]);
            return response != null;
        }

        public async Task<bool> UpdatePlaylist(NavidromeCredentials credentials, string playlistId, string? name, string[] songIdsToAdd, int[] songIndexesToRemove)
        {
            List<(string, string)> parameters = [("playlistId", playlistId)];

            if (name != null)
            {
                parameters.Add(("name", name));
            }

            parameters.AddRange(songIdsToAdd.Select(id => ("songIdToAdd", id)));
            parameters.AddRange(songIndexesToRemove.Select(index => ("songIndexToRemove", index.ToString())));

            var response = await GetOkOrNotFound("updatePlaylist", credentials, [.. parameters]);
            return response != null;
        }

        public async Task<bool> DeletePlaylist(NavidromeCredentials credentials, string playlistId)
        {
            var response = await GetOkOrNotFound("deletePlaylist", credentials, [("id", playlistId)]);
            return response != null;
        }

        public async Task<bool> Scrobble(NavidromeCredentials credentials, string songId, bool submission)
        {
            var response = await GetOkOrNotFound("scrobble", credentials, [("id", songId), ("submission", submission ? "true" : "false")]);
            return response != null;
        }

        public async Task<NavidromePlayQueue?> GetPlayQueue(NavidromeCredentials credentials)
        {
            var response = await GetOkOrNotFound("getPlayQueue", credentials, []);
            return response?.PlayQueue;
        }

        public async Task SavePlayQueue(NavidromeCredentials credentials, string[] songIds, string? currentSongId, long positionMs)
        {
            List<(string, string)> parameters = [.. songIds.Select(id => ("id", id)), ("position", positionMs.ToString())];

            if (currentSongId != null)
            {
                parameters.Add(("current", currentSongId));
            }

            // As a form, not a web address: a long queue makes an address of 26 KB, and a proxy in front of Navidrome
            // refuses anything over 8 KB by default, so the old queue would stay the saved one
            await PostOk("savePlayQueue", credentials, [.. parameters]);
        }

        public Task<NavidromeBinaryResponse?> GetCoverArt(NavidromeCredentials credentials, string coverArtId, int size)
        {
            return GetBinary("getCoverArt", credentials, [("id", coverArtId), ("size", size.ToString())], null);
        }

        public Task<NavidromeBinaryResponse?> Stream(NavidromeCredentials credentials, string songId, int maxBitRate, string? format, string? range)
        {
            // A transcoded stream otherwise comes chunked with no length, and an MP3 piped out of ffmpeg carries no
            // duration either, so Android's player can't tell how long the song is or seek in it (the notification's
            // progress sits at the end). Navidrome then sends the length it expects and keeps the body to that length.
            // Files that aren't transcoded already have their real length
            List<(string, string)> parameters = [("id", songId), ("maxBitRate", maxBitRate.ToString()), ("estimateContentLength", "true")];

            if (format != null)
            {
                parameters.Add(("format", format));
            }

            return GetBinary("stream", credentials, [.. parameters], range);
        }

        private async Task<NavidromeResponse> GetOk(string endpoint, NavidromeCredentials credentials, (string Key, string Value)[] parameters)
        {
            var response = await GetJson(endpoint, credentials, parameters);
            return response.IsOk ? response : throw Failed(endpoint, response);
        }

        private async Task<NavidromeResponse> PostOk(string endpoint, NavidromeCredentials credentials, (string Key, string Value)[] parameters)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, BuildUrl(endpoint, credentials, []))
            {
                Content = new FormUrlEncodedContent(parameters.Select(x => KeyValuePair.Create(x.Key, x.Value)))
            };
            var response = await SendForJson(endpoint, request);
            return response.IsOk ? response : throw Failed(endpoint, response);
        }

        /// <summary>Null when Navidrome says the item doesn't exist (error 70)</summary>
        private async Task<NavidromeResponse?> GetOkOrNotFound(string endpoint, NavidromeCredentials credentials, (string Key, string Value)[] parameters)
        {
            var response = await GetJson(endpoint, credentials, parameters);

            if (response.IsOk)
            {
                return response;
            }

            return response.Error?.Code == NavidromeErrorCodes.NotFound ? null : throw Failed(endpoint, response);
        }

        private async Task<NavidromeResponse> GetJson(string endpoint, NavidromeCredentials credentials, (string Key, string Value)[] parameters)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, BuildUrl(endpoint, credentials, parameters));
            return await SendForJson(endpoint, request);
        }

        private async Task<NavidromeResponse> SendForJson(string endpoint, HttpRequestMessage request)
        {
            using var response = await Send(endpoint, request, HttpCompletionOption.ResponseContentRead);

            if (!response.IsSuccessStatusCode)
            {
                throw new ExternalServiceException($"Navidrome {endpoint} returned HTTP {(int)response.StatusCode}");
            }

            var body = await response.Content.ReadAsStringAsync();
            return ParseResponse(endpoint, body);
        }

        private async Task<NavidromeBinaryResponse?> GetBinary(string endpoint, NavidromeCredentials credentials, (string Key, string Value)[] parameters, string? range)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, BuildUrl(endpoint, credentials, parameters));

            if (range != null)
            {
                request.Headers.TryAddWithoutValidation("Range", range);
            }

            var response = await Send(endpoint, request, HttpCompletionOption.ResponseHeadersRead);
            var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";

            // Binary endpoints report errors as a JSON (or XML) body instead of the file
            if (contentType.Contains("json") || contentType.Contains("xml"))
            {
                using (response)
                {
                    var body = await response.Content.ReadAsStringAsync();
                    var error = contentType.Contains("json") ? ParseResponse(endpoint, body) : null;

                    if (error?.Error?.Code == NavidromeErrorCodes.NotFound || response.StatusCode == HttpStatusCode.NotFound)
                    {
                        return null;
                    }

                    throw new ExternalServiceException($"Navidrome {endpoint} failed: {error?.Error?.Message ?? body}");
                }
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                response.Dispose();
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                response.Dispose();
                throw new ExternalServiceException($"Navidrome {endpoint} returned HTTP {(int)response.StatusCode}");
            }

            return new NavidromeBinaryResponse
            {
                Content = new ResponseOwningStream(await response.Content.ReadAsStreamAsync(), response),
                ContentType = contentType,
                ContentLength = response.Content.Headers.ContentLength,
                ContentRange = response.Content.Headers.ContentRange?.ToString(),
                IsPartial = response.StatusCode == HttpStatusCode.PartialContent,
                AcceptsRanges = response.Headers.AcceptRanges.Contains("bytes")
            };
        }

        private async Task<HttpResponseMessage> Send(string endpoint, HttpRequestMessage request, HttpCompletionOption completionOption)
        {
            try
            {
                return await httpClient.SendAsync(request, completionOption);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                Log.Error(ex, $"[Navidrome] {endpoint} could not reach Navidrome");
                throw new ExternalServiceException($"Could not reach Navidrome ({endpoint})", ex);
            }
        }

        private static NavidromeResponse ParseResponse(string endpoint, string body)
        {
            try
            {
                return JsonSerializer.Deserialize<NavidromeEnvelope>(body, _jsonOptions)?.Response
                    ?? throw new ExternalServiceException($"Navidrome {endpoint} returned an empty response");
            }
            catch (JsonException ex)
            {
                throw new ExternalServiceException($"Navidrome {endpoint} returned something that isn't Subsonic JSON", ex);
            }
        }

        private static ExternalServiceException Failed(string endpoint, NavidromeResponse response)
        {
            Log.Warning($"[Navidrome] {endpoint} failed with {response.Error?.Code}: {response.Error?.Message}");
            return new ExternalServiceException($"Navidrome {endpoint} failed: {response.Error?.Message ?? "unknown error"}");
        }

        private Uri BuildUrl(string endpoint, NavidromeCredentials credentials, (string Key, string Value)[] parameters)
        {
            var baseUrl = environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.NavidromeUrl).TrimEnd('/');
            var salt = Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();
            var token = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(credentials.Password + salt))).ToLowerInvariant();

            var query = new StringBuilder();
            query.Append($"u={Uri.EscapeDataString(credentials.Username)}&t={token}&s={salt}&v={ApiVersion}&c={ClientName}&f=json");

            foreach (var (key, value) in parameters)
            {
                query.Append($"&{key}={Uri.EscapeDataString(value)}");
            }

            return new Uri($"{baseUrl}/rest/{endpoint}?{query}");
        }
    }
}
