using Rabbithole.Domain.DTOs.ListenBrainz;
using Rabbithole.Domain.Interfaces.Helpers.ListenBrainz;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Rabbithole.Domain.MockListenBrainz
{
    /// <summary>
    /// DEBUG-only stand-in for ListenBrainz, used alongside the mock Navidrome (the NavidromeUrl setting is empty): a real
    /// account's songs would never be in the made-up library. Every username exists and gets the same playlists, stats and listening history.
    /// </summary>
    public class MockListenBrainzClient : IListenBrainzClient
    {
        // Playlist ids are handed out per user, so a playlist page knows who it was made for
        private readonly ConcurrentDictionary<string, (string Username, MockListenBrainzData.MockPlaylist Playlist)> _issued = [];

        public Task<bool> UserExists(string username)
        {
            return Task.FromResult(!string.IsNullOrWhiteSpace(username));
        }

        public Task<ListenBrainzPlaylist[]?> GetCreatedForPlaylists(string username, int count)
        {
            ListenBrainzPlaylist[] playlists = [.. MockListenBrainzData.Playlists.Take(count).Select(x => ToPlaylist(username, x, withTracks: false))];
            return Task.FromResult<ListenBrainzPlaylist[]?>(playlists);
        }

        public Task<ListenBrainzPlaylist?> GetPlaylist(string playlistId)
        {
            return Task.FromResult(_issued.TryGetValue(playlistId.ToLowerInvariant(), out var issued)
                ? ToPlaylist(issued.Username, issued.Playlist, withTracks: true)
                : null);
        }

        public Task<ListenBrainzArtistStat[]?> GetTopArtists(string username, string range, int count)
        {
            ListenBrainzArtistStat[] stats = [.. MockListenBrainzData.TopArtists.Take(count).Select(x => new ListenBrainzArtistStat { ArtistName = x.Artist, ListenCount = x.ListenCount })];
            return Task.FromResult<ListenBrainzArtistStat[]?>(stats);
        }

        public Task<ListenBrainzListen[]?> GetListens(string username, DateTime before, int count)
        {
            return Task.FromResult<ListenBrainzListen[]?>(MockListenHistory.Before(before, count));
        }

        private ListenBrainzPlaylist ToPlaylist(string username, MockListenBrainzData.MockPlaylist playlist, bool withTracks)
        {
            var id = PlaylistId(username, playlist.Kind);
            _issued[id] = (username, playlist);
            var created = DateTime.UtcNow.Date.AddDays(-playlist.DaysAgo).AddHours(6);

            return new ListenBrainzPlaylist
            {
                Title = $"{playlist.Name} for {username}, week of {created:yyyy-MM-dd ddd}",
                Annotation = playlist.Description,
                Date = created,
                Identifier = $"https://listenbrainz.org/playlist/{id}",
                Extension = new ListenBrainzPlaylistExtensions
                {
                    Playlist = new ListenBrainzPlaylistExtension
                    {
                        CreatedFor = username,
                        AdditionalMetadata = new ListenBrainzPlaylistMetadata
                        {
                            AlgorithmMetadata = new ListenBrainzAlgorithmMetadata { SourcePatch = playlist.Kind },
                            ExpiresAt = created.AddDays(14)
                        }
                    }
                },
                Track = withTracks ? [.. playlist.Tracks.Select(ToTrack)] : []
            };
        }

        private static ListenBrainzTrack ToTrack(MockListenBrainzData.MockTrack track) => new()
        {
            Title = track.Title,
            Creator = track.Artist,
            Album = track.Album,
            Duration = track.DurationSeconds * 1000,
            Identifier = JsonSerializer.SerializeToElement(new[] { $"https://musicbrainz.org/recording/{StableGuid(track.Artist + track.Title)}" })
        };

        private static string PlaylistId(string username, string kind) => StableGuid($"{username.ToLowerInvariant()}|{kind}");

        /// <summary>The same id each time a playlist is handed out to the same user</summary>
        private static string StableGuid(string value) => new Guid(MD5.HashData(Encoding.UTF8.GetBytes(value))).ToString();
    }
}
