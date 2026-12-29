using Rabbithole.Domain.DTOs.Navidrome;

namespace Rabbithole.Domain.MockNavidrome
{
    /// <summary>
    /// The made-up library the DEBUG mock Navidrome serves: the albums and playlists from the design canvas.
    /// Built once; MockNavidromeClient copies what it hands out so callers can't change it.
    /// </summary>
    public class MockLibraryData
    {
        public NavidromeArtist[] Artists { get; }
        public NavidromeAlbum[] Albums { get; }
        public NavidromeSong[] Songs { get; }
        public List<NavidromePlaylist> Playlists { get; }

        /// <summary>Two colours per album for the generated cover art</summary>
        public Dictionary<string, (string Background, string Glow)> CoverColours { get; } = [];

        private static readonly (string Artist, string Album, int Year, string[] Genres, int DaysAgo, string Background, string Glow, string[] Songs)[] _albums =
        [
            ("The Lowlands", "Paper Moons", 2024, ["Indie Pop", "Dream Pop"], 3, "#1F3A4D", "#E8B04A", ["Harbour Lights", "Paper Cranes", "Driftwood", "Quiet Engine", "Morning Static", "Lanterns", "Low Tide", "Coastline"]),
            ("Marlow Pike", "Saltwater Hymns", 2023, ["Folk"], 2, "#3D1F2E", "#F07C5A", ["Tidewater", "Brine", "Chapel of Gulls", "Undertow", "Last Ferry", "Saltwater Hymn"]),
            ("Neon Orchard", "Static Bloom", 2025, ["Electronic"], 1, "#1E2B1F", "#9BD36A", ["Overgrown", "Static Bloom", "Pollen Count", "Greenhouse", "Night Garden", "Photosynthesis", "Seedbank"]),
            ("Kestrel & Vine", "Low Orbit", 2022, ["Electronic", "Dream Pop"], 5, "#22203A", "#C9C2F0", ["Satellite Heart", "Low Orbit", "Re-entry", "Weightless", "Ground Control", "Apogee"]),
            ("Juno Grey", "After Hours Radio", 2024, ["Jazz"], 6, "#3A2A12", "#F2D3A0", ["Dial Tone", "After Hours", "Late Request", "Frequency", "Sign Off"]),
            ("The Tall Pines", "Northbound", 1998, ["Folk", "Rock"], 40, "#2B1C3F", "#E86AA6", ["Northern Line", "Timber", "First Snow", "Compass", "Switchback", "Treeline", "Homeward"]),
            ("Ada Wren", "Glass Harbour", 2014, ["Indie Pop"], 60, "#0F2E33", "#5CC8C1", ["Half Light", "Glass Harbour", "Breakwater", "Sea Glass", "Lighthouse Keeper", "Slack Water"]),
            ("Ada Wren", "Paper Boats", 2009, ["Indie Pop"], 90, "#2E2A10", "#E8D95C", ["Paper Boats", "Rain Gauge", "Puddles", "Weathervane", "Monsoon"])
        ];

        // Plays per song, so "On repeat" and "Recently played" have something to show
        private static readonly Dictionary<string, int> _playCounts = new()
        {
            ["Harbour Lights"] = 86,
            ["Tidewater"] = 61,
            ["Half Light"] = 54,
            ["Satellite Heart"] = 47,
            ["Overgrown"] = 39,
            ["Northern Line"] = 33,
            ["Paper Cranes"] = 28,
            ["Driftwood"] = 21,
            ["Low Orbit"] = 18,
            ["Glass Harbour"] = 15,
            ["After Hours"] = 12,
            ["Brine"] = 9
        };

        private static readonly string[] _starredSongs = ["Harbour Lights", "Tidewater", "Half Light", "Satellite Heart", "Overgrown", "Northern Line", "After Hours", "Sea Glass", "Lanterns", "Timber"];

        public MockLibraryData()
        {
            var now = DateTime.UtcNow;
            var artists = new Dictionary<string, NavidromeArtist>();
            var albums = new List<NavidromeAlbum>();
            var songs = new List<NavidromeSong>();

            for (var albumIndex = 0; albumIndex < _albums.Length; albumIndex++)
            {
                var (artistName, albumName, year, genres, daysAgo, background, glow, songNames) = _albums[albumIndex];

                if (!artists.TryGetValue(artistName, out var artist))
                {
                    artist = new NavidromeArtist { Id = $"ar-{artists.Count + 1}", Name = artistName, CoverArt = $"al-{albumIndex + 1}" };
                    artists[artistName] = artist;
                }

                var albumId = $"al-{albumIndex + 1}";
                CoverColours[albumId] = (background, glow);

                var albumSongs = songNames.Select((title, songIndex) => new NavidromeSong
                {
                    Id = $"{albumId}-tr-{songIndex + 1}",
                    Title = title,
                    Album = albumName,
                    AlbumId = albumId,
                    Artist = artistName,
                    ArtistId = artist.Id,
                    Track = songIndex + 1,
                    DiscNumber = 1,
                    Year = year,
                    Genre = genres[0],
                    CoverArt = albumId,
                    // Deterministic lengths between 2:31 and 4:59
                    Duration = 151 + (StableHash.Of(albumName + title) % 148),
                    BitRate = 320,
                    Suffix = "wav",
                    ContentType = "audio/wav",
                    PlayCount = _playCounts.GetValueOrDefault(title),
                    Starred = _starredSongs.Contains(title) ? now.AddDays(-albumIndex - 1) : null,
                    Created = now.AddDays(-daysAgo),
                    // Every other song is tagged, from very quiet (-26 LUFS) to very loud (-6); the rest are measured
                    ReplayGain = songIndex % 2 == 0
                        ? new NavidromeReplayGain { TrackGain = 8 - (StableHash.Of(title + albumName) % 21), TrackPeak = 0.9 }
                        : null
                }).ToArray();

                songs.AddRange(albumSongs);
                albums.Add(new NavidromeAlbum
                {
                    Id = albumId,
                    Name = albumName,
                    Artist = artistName,
                    ArtistId = artist.Id,
                    CoverArt = albumId,
                    SongCount = albumSongs.Length,
                    Duration = albumSongs.Sum(x => x.Duration),
                    Year = year,
                    Genre = genres[0],
                    Genres = [.. genres.Select(x => new NavidromeItemGenre { Name = x })],
                    PlayCount = albumSongs.Sum(x => x.PlayCount ?? 0),
                    Created = now.AddDays(-daysAgo),
                    Played = albumSongs.Any(x => x.PlayCount > 0) ? now.AddHours(-(albumIndex * 7) - 1) : null
                });
                artist.AlbumCount++;
            }

            Artists = [.. artists.Values];
            Albums = [.. albums];
            Songs = [.. songs];

            NavidromePlaylist Playlist(string id, string name, string coverAlbumId, int daysAgo, string[] titles) => new()
            {
                Id = id,
                Name = name,
                Owner = "bestie",
                CoverArt = coverAlbumId,
                Created = now.AddDays(-daysAgo - 30),
                Changed = now.AddDays(-daysAgo),
                Entry = [.. titles.Select(title => Songs.First(x => x.Title == title))]
            };

            Playlists =
            [
                Playlist("pl-1", "Late Night Drives", "al-6", 1, ["Northern Line", "Satellite Heart", "Half Light", "After Hours", "Low Orbit", "Night Garden", "Sign Off", "Lighthouse Keeper"]),
                Playlist("pl-2", "Sunday Kitchen", "al-5", 4, ["Dial Tone", "Paper Boats", "Rain Gauge", "Greenhouse", "Coastline", "Puddles"]),
                Playlist("pl-3", "Gym Rotation", "al-2", 9, ["Tidewater", "Undertow", "Overgrown", "Pollen Count", "Re-entry", "Switchback", "Breakwater"])
            ];
        }
    }
}
