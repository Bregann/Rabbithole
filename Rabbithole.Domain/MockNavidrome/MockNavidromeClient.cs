using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using System.Text.Json;

namespace Rabbithole.Domain.MockNavidrome
{
    /// <summary>
    /// DEBUG-only stand-in for Navidrome, used when the NavidromeUrl setting is empty, so the app runs with no server.
    /// Accepts any username and password; stars, playlists, plays and the play queue are kept in memory.
    /// </summary>
    public class MockNavidromeClient : INavidromeClient
    {
        private readonly MockLibraryData _data = new();
        private readonly Dictionary<string, NavidromePlayQueue> _playQueues = [];
        private readonly Dictionary<string, byte[]> _audioCache = [];
        private readonly Lock _lock = new();
        private int _nextPlaylistId = 100;

        public Task<bool> Ping(NavidromeCredentials credentials)
        {
            return Task.FromResult(!string.IsNullOrWhiteSpace(credentials.Username) && !string.IsNullOrWhiteSpace(credentials.Password));
        }

        public Task<NavidromeScanStatus> GetScanStatus(NavidromeCredentials credentials)
        {
            return Task.FromResult(new NavidromeScanStatus { Count = _data.Songs.Length });
        }

        /// <summary>The mock library is fixed, so a scan is over at once</summary>
        public Task<bool> StartScan(NavidromeCredentials credentials) => Task.FromResult(true);

        public Task<NavidromeAlbum[]> GetAlbumList(NavidromeCredentials credentials, string type, int size, int offset)
        {
            lock (_lock)
            {
                IEnumerable<NavidromeAlbum> albums = type switch
                {
                    NavidromeAlbumListType.Newest => _data.Albums.OrderByDescending(x => x.Created),
                    NavidromeAlbumListType.Recent => _data.Albums.Where(x => x.Played != null).OrderByDescending(x => x.Played),
                    NavidromeAlbumListType.Frequent => _data.Albums.Where(x => x.PlayCount > 0).OrderByDescending(x => x.PlayCount),
                    NavidromeAlbumListType.Starred => _data.Albums.Where(x => x.Starred != null),
                    _ => _data.Albums.OrderBy(x => x.Name)
                };

                return Task.FromResult(albums.Skip(offset).Take(size).Select(CopyAlbum).ToArray());
            }
        }

        public Task<NavidromeAlbum[]> GetAlbumsByGenre(NavidromeCredentials credentials, string genre, int size, int offset)
        {
            lock (_lock)
            {
                return Task.FromResult(_data.Albums
                    .Where(x => x.Genres.Any(g => g.Name == genre))
                    .OrderBy(x => x.Name)
                    .Skip(offset)
                    .Take(size)
                    .Select(CopyAlbum)
                    .ToArray());
            }
        }

        public Task<NavidromeAlbum[]> GetAlbumsByYear(NavidromeCredentials credentials, int fromYear, int toYear, int size, int offset)
        {
            lock (_lock)
            {
                // Like Navidrome: newest first when the range is given backwards
                var inRange = _data.Albums.Where(x => x.Year >= Math.Min(fromYear, toYear) && x.Year <= Math.Max(fromYear, toYear));
                var ordered = fromYear <= toYear ? inRange.OrderBy(x => x.Year).ThenBy(x => x.Name) : inRange.OrderByDescending(x => x.Year).ThenBy(x => x.Name);
                return Task.FromResult(ordered.Skip(offset).Take(size).Select(CopyAlbum).ToArray());
            }
        }

        public Task<NavidromeGenre[]> GetGenres(NavidromeCredentials credentials)
        {
            lock (_lock)
            {
                var genres = _data.Albums
                    .SelectMany(album => album.Genres.Select(genre => (Genre: genre.Name, Album: album)))
                    .GroupBy(x => x.Genre)
                    .Select(group => new NavidromeGenre
                    {
                        Value = group.Key,
                        AlbumCount = group.Count(),
                        SongCount = group.Sum(x => x.Album.SongCount)
                    })
                    .OrderBy(x => x.Value)
                    .ToArray();

                return Task.FromResult(genres);
            }
        }

        public Task<NavidromeSong[]> GetSongsByGenre(NavidromeCredentials credentials, string genre, int count, int offset)
        {
            lock (_lock)
            {
                return Task.FromResult(SongsInGenre(genre).Skip(offset).Take(count).Select(Copy).ToArray());
            }
        }

        public Task<NavidromeAlbum?> GetAlbum(NavidromeCredentials credentials, string albumId)
        {
            lock (_lock)
            {
                var album = _data.Albums.FirstOrDefault(x => x.Id == albumId);

                if (album == null)
                {
                    return Task.FromResult<NavidromeAlbum?>(null);
                }

                var copy = CopyAlbum(album);
                copy.Song = [.. _data.Songs.Where(x => x.AlbumId == albumId).Select(Copy)];
                return Task.FromResult<NavidromeAlbum?>(copy);
            }
        }

        public Task<NavidromeArtist[]> GetArtists(NavidromeCredentials credentials)
        {
            lock (_lock)
            {
                return Task.FromResult(_data.Artists.OrderBy(x => x.Name).Select(CopyArtist).ToArray());
            }
        }

        public Task<NavidromeArtist?> GetArtist(NavidromeCredentials credentials, string artistId)
        {
            lock (_lock)
            {
                var artist = _data.Artists.FirstOrDefault(x => x.Id == artistId);

                if (artist == null)
                {
                    return Task.FromResult<NavidromeArtist?>(null);
                }

                var copy = CopyArtist(artist);
                copy.Album = [.. _data.Albums.Where(x => x.ArtistId == artistId).OrderByDescending(x => x.Year).Select(CopyAlbum)];
                return Task.FromResult<NavidromeArtist?>(copy);
            }
        }

        public Task<NavidromeSong[]> GetRandomSongs(NavidromeCredentials credentials, int size)
        {
            lock (_lock)
            {
                return Task.FromResult(_data.Songs.OrderBy(_ => Random.Shared.Next()).Take(size).Select(Copy).ToArray());
            }
        }

        public Task<NavidromeSong[]> GetRandomSongs(NavidromeCredentials credentials, int size, string? genre, int? fromYear, int? toYear)
        {
            lock (_lock)
            {
                var songs = genre == null ? _data.Songs : SongsInGenre(genre);

                return Task.FromResult(songs
                    .Where(x => (fromYear == null || x.Year >= fromYear) && (toYear == null || x.Year <= toYear))
                    .OrderBy(_ => Random.Shared.Next())
                    .Take(size)
                    .Select(Copy)
                    .ToArray());
            }
        }

        public Task<NavidromeSong?> GetSong(NavidromeCredentials credentials, string songId)
        {
            lock (_lock)
            {
                var song = _data.Songs.FirstOrDefault(x => x.Id == songId);
                return Task.FromResult(song == null ? null : Copy(song));
            }
        }

        public Task<NavidromeStructuredLyrics[]?> GetLyrics(NavidromeCredentials credentials, string songId)
        {
            var song = _data.Songs.FirstOrDefault(x => x.Id == songId);

            if (song == null)
            {
                return Task.FromResult<NavidromeStructuredLyrics[]?>(null);
            }

            var synced = MockLyrics.NavidromeSyncedAlbumIds.Contains(song.AlbumId);

            if (!synced && !MockLyrics.NavidromePlainAlbumIds.Contains(song.AlbumId))
            {
                return Task.FromResult<NavidromeStructuredLyrics[]?>([]);
            }

            var lyrics = new NavidromeStructuredLyrics
            {
                Lang = "eng",
                Synced = synced,
                Line = [.. MockLyrics.Lines(song).Select(x => new NavidromeLyricsLine { Start = synced ? x.StartMs : null, Value = x.Text })]
            };

            return Task.FromResult<NavidromeStructuredLyrics[]?>([lyrics]);
        }

        /// <summary>Like Navidrome's (similar artists from Last.fm): songs by every other artist, in a fixed shuffle per id</summary>
        public Task<NavidromeSong[]> GetSimilarSongs(NavidromeCredentials credentials, string id, int count)
        {
            lock (_lock)
            {
                var artistId = _data.Songs.FirstOrDefault(x => x.Id == id)?.ArtistId
                    ?? _data.Albums.FirstOrDefault(x => x.Id == id)?.ArtistId
                    ?? _data.Artists.FirstOrDefault(x => x.Id == id)?.Id;

                if (artistId == null)
                {
                    return Task.FromResult<NavidromeSong[]>([]);
                }

                return Task.FromResult(_data.Songs
                    .Where(x => x.ArtistId != artistId)
                    .OrderBy(x => StableHash.Of(id + x.Id))
                    .Take(count)
                    .Select(Copy)
                    .ToArray());
            }
        }

        public Task<NavidromeSearchResult> GetStarred(NavidromeCredentials credentials)
        {
            lock (_lock)
            {
                return Task.FromResult(new NavidromeSearchResult
                {
                    Artist = [.. _data.Artists.Where(x => x.Starred != null).Select(CopyArtist)],
                    Album = [.. _data.Albums.Where(x => x.Starred != null).Select(CopyAlbum)],
                    Song = [.. _data.Songs.Where(x => x.Starred != null).OrderByDescending(x => x.Starred).Select(Copy)]
                });
            }
        }

        public Task<NavidromeSearchResult> Search(NavidromeCredentials credentials, string query, int artistCount, int albumCount, int songCount)
        {
            // Like Navidrome: every word has to appear somewhere in the item's title, artist or album
            var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            bool Matches(params string?[] fields)
            {
                var text = string.Join(' ', fields.OfType<string>());
                return words.All(word => text.Contains(word, StringComparison.OrdinalIgnoreCase));
            }

            lock (_lock)
            {
                return Task.FromResult(new NavidromeSearchResult
                {
                    Artist = [.. _data.Artists.Where(x => Matches(x.Name)).Take(artistCount).Select(CopyArtist)],
                    Album = [.. _data.Albums.Where(x => Matches(x.Name, x.Artist)).Take(albumCount).Select(CopyAlbum)],
                    Song = [.. _data.Songs.Where(x => Matches(x.Title, x.Artist, x.Album)).Take(songCount).Select(Copy)]
                });
            }
        }

        public Task<NavidromeSong[]> GetSongs(NavidromeCredentials credentials, int count, int offset)
        {
            lock (_lock)
            {
                return Task.FromResult(_data.Songs.Skip(offset).Take(count).Select(Copy).ToArray());
            }
        }

        public Task<bool> SetStarred(NavidromeCredentials credentials, string id, bool starred)
        {
            lock (_lock)
            {
                DateTime? value = starred ? DateTime.UtcNow : null;
                var song = _data.Songs.FirstOrDefault(x => x.Id == id);
                var album = _data.Albums.FirstOrDefault(x => x.Id == id);
                var artist = _data.Artists.FirstOrDefault(x => x.Id == id);

                if (song != null)
                {
                    song.Starred = value;
                }
                else if (album != null)
                {
                    album.Starred = value;
                }
                else if (artist != null)
                {
                    artist.Starred = value;
                }
                else
                {
                    return Task.FromResult(false);
                }

                return Task.FromResult(true);
            }
        }

        public Task<NavidromePlaylist[]> GetPlaylists(NavidromeCredentials credentials)
        {
            lock (_lock)
            {
                return Task.FromResult(_data.Playlists.Select(x => CopyPlaylist(x, false)).ToArray());
            }
        }

        public Task<NavidromePlaylist?> GetPlaylist(NavidromeCredentials credentials, string playlistId)
        {
            lock (_lock)
            {
                var playlist = _data.Playlists.FirstOrDefault(x => x.Id == playlistId);
                return Task.FromResult(playlist == null ? null : CopyPlaylist(playlist, true));
            }
        }

        public Task<NavidromePlaylist?> CreatePlaylist(NavidromeCredentials credentials, string name, string[] songIds)
        {
            lock (_lock)
            {
                var playlist = new NavidromePlaylist
                {
                    Id = $"pl-{_nextPlaylistId++}",
                    Name = name,
                    Owner = credentials.Username,
                    Created = DateTime.UtcNow,
                    Changed = DateTime.UtcNow,
                    Entry = SongsById(songIds)
                };

                _data.Playlists.Add(playlist);
                return Task.FromResult<NavidromePlaylist?>(CopyPlaylist(playlist, true));
            }
        }

        public Task<bool> ReplacePlaylistSongs(NavidromeCredentials credentials, string playlistId, string[] songIds)
        {
            lock (_lock)
            {
                var playlist = _data.Playlists.FirstOrDefault(x => x.Id == playlistId);

                if (playlist == null)
                {
                    return Task.FromResult(false);
                }

                playlist.Entry = SongsById(songIds);
                playlist.Changed = DateTime.UtcNow;
                return Task.FromResult(true);
            }
        }

        public Task<bool> UpdatePlaylist(NavidromeCredentials credentials, string playlistId, string? name, string[] songIdsToAdd, int[] songIndexesToRemove)
        {
            lock (_lock)
            {
                var playlist = _data.Playlists.FirstOrDefault(x => x.Id == playlistId);

                if (playlist == null)
                {
                    return Task.FromResult(false);
                }

                playlist.Name = name ?? playlist.Name;
                playlist.Entry = [.. playlist.Entry.Where((_, index) => !songIndexesToRemove.Contains(index)), .. SongsById(songIdsToAdd)];
                playlist.Changed = DateTime.UtcNow;
                return Task.FromResult(true);
            }
        }

        public Task<bool> DeletePlaylist(NavidromeCredentials credentials, string playlistId)
        {
            lock (_lock)
            {
                return Task.FromResult(_data.Playlists.RemoveAll(x => x.Id == playlistId) > 0);
            }
        }

        public Task<bool> Scrobble(NavidromeCredentials credentials, string songId, bool submission)
        {
            lock (_lock)
            {
                var song = _data.Songs.FirstOrDefault(x => x.Id == songId);

                if (song == null)
                {
                    return Task.FromResult(false);
                }

                if (submission)
                {
                    song.PlayCount = (song.PlayCount ?? 0) + 1;

                    var album = _data.Albums.First(x => x.Id == song.AlbumId);
                    album.PlayCount = (album.PlayCount ?? 0) + 1;
                    album.Played = DateTime.UtcNow;
                }

                return Task.FromResult(true);
            }
        }

        public Task<NavidromePlayQueue?> GetPlayQueue(NavidromeCredentials credentials)
        {
            lock (_lock)
            {
                if (!_playQueues.TryGetValue(credentials.Username, out var queue))
                {
                    return Task.FromResult<NavidromePlayQueue?>(null);
                }

                return Task.FromResult<NavidromePlayQueue?>(new NavidromePlayQueue
                {
                    Current = queue.Current,
                    Position = queue.Position,
                    Changed = queue.Changed,
                    Entry = [.. queue.Entry.Select(Copy)]
                });
            }
        }

        public Task SavePlayQueue(NavidromeCredentials credentials, string[] songIds, string? currentSongId, long positionMs)
        {
            lock (_lock)
            {
                // Like Navidrome, saving no songs clears the queue
                if (songIds.Length == 0)
                {
                    _playQueues.Remove(credentials.Username);
                    return Task.CompletedTask;
                }

                _playQueues[credentials.Username] = new NavidromePlayQueue
                {
                    Current = currentSongId,
                    Position = positionMs,
                    Changed = DateTime.UtcNow,
                    Entry = SongsById(songIds)
                };
                return Task.CompletedTask;
            }
        }

        public Task<NavidromeBinaryResponse?> GetCoverArt(NavidromeCredentials credentials, string coverArtId, int size)
        {
            if (!_data.CoverColours.TryGetValue(coverArtId, out var colours))
            {
                return Task.FromResult<NavidromeBinaryResponse?>(null);
            }

            var svg = MockMedia.CoverArtSvg(colours.Background, colours.Glow, coverArtId);
            return Task.FromResult<NavidromeBinaryResponse?>(new NavidromeBinaryResponse
            {
                Content = new MemoryStream(svg),
                ContentType = "image/svg+xml",
                ContentLength = svg.Length
            });
        }

        public Task<NavidromeBinaryResponse?> Stream(NavidromeCredentials credentials, string songId, int maxBitRate, string? format, string? range)
        {
            var song = _data.Songs.FirstOrDefault(x => x.Id == songId);

            if (song == null)
            {
                return Task.FromResult<NavidromeBinaryResponse?>(null);
            }

            var audio = GetAudio(song);
            var (start, end) = ParseRange(range, audio.Length);
            var length = end - start + 1;

            return Task.FromResult<NavidromeBinaryResponse?>(new NavidromeBinaryResponse
            {
                Content = new MemoryStream(audio, (int)start, (int)length, false),
                ContentType = "audio/wav",
                ContentLength = length,
                ContentRange = range == null ? null : $"bytes {start}-{end}/{audio.Length}",
                IsPartial = range != null,
                AcceptsRanges = true
            });
        }

        private byte[] GetAudio(NavidromeSong song)
        {
            lock (_lock)
            {
                if (_audioCache.TryGetValue(song.Id, out var cached))
                {
                    return cached;
                }

                // Keep only a few songs' audio in memory
                if (_audioCache.Count >= 6)
                {
                    _audioCache.Remove(_audioCache.Keys.First());
                }

                var audio = MockMedia.SongWav(song.Id, song.Duration);
                _audioCache[song.Id] = audio;
                return audio;
            }
        }

        private static (long Start, long End) ParseRange(string? range, long length)
        {
            if (range == null || !range.StartsWith("bytes=", StringComparison.Ordinal))
            {
                return (0, length - 1);
            }

            var parts = range["bytes=".Length..].Split('-');
            var start = long.TryParse(parts[0], out var s) ? s : 0;
            var end = parts.Length > 1 && long.TryParse(parts[1], out var e) ? Math.Min(e, length - 1) : length - 1;
            return (Math.Min(start, length - 1), end);
        }

        /// <summary>A song takes every genre of its album, as tagging a whole album usually does</summary>
        private IEnumerable<NavidromeSong> SongsInGenre(string genre)
        {
            var albumIds = _data.Albums.Where(x => x.Genres.Any(g => g.Name == genre)).Select(x => x.Id).ToHashSet();
            return _data.Songs.Where(x => x.AlbumId != null && albumIds.Contains(x.AlbumId));
        }

        private NavidromeSong[] SongsById(string[] songIds)
        {
            return [.. songIds.Select(id => _data.Songs.FirstOrDefault(x => x.Id == id)).OfType<NavidromeSong>()];
        }

        private NavidromePlaylist CopyPlaylist(NavidromePlaylist playlist, bool withSongs)
        {
            var copy = Clone(playlist);
            copy.SongCount = playlist.Entry.Length;
            copy.Duration = playlist.Entry.Sum(x => x.Duration);
            copy.Entry = withSongs ? [.. playlist.Entry.Select(x => Copy(_data.Songs.First(s => s.Id == x.Id)))] : [];
            return copy;
        }

        private static NavidromeSong Copy(NavidromeSong song) => Clone(song);

        private static NavidromeAlbum CopyAlbum(NavidromeAlbum album)
        {
            var copy = Clone(album);
            copy.Song = [];
            return copy;
        }

        private static NavidromeArtist CopyArtist(NavidromeArtist artist)
        {
            var copy = Clone(artist);
            copy.Album = [];
            return copy;
        }

        private static T Clone<T>(T value)
        {
            return JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value))!;
        }
    }
}
