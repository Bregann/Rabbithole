namespace Rabbithole.Domain.DTOs.Navidrome
{
    /// <summary>A Subsonic "Child": one song</summary>
    public class NavidromeSong
    {
        public string Id { get; set; } = "";
        public string Title { get; set; } = "";
        public string? Album { get; set; }
        public string? AlbumId { get; set; }
        public string? Artist { get; set; }
        public string? ArtistId { get; set; }
        public int? Track { get; set; }
        public int? DiscNumber { get; set; }
        public int? Year { get; set; }
        public string? Genre { get; set; }
        public string? CoverArt { get; set; }
        public int Duration { get; set; }
        public int? BitRate { get; set; }
        public string? Suffix { get; set; }
        public string? ContentType { get; set; }
        public long? Size { get; set; }
        public DateTime? Starred { get; set; }
        public int? PlayCount { get; set; }
        public DateTime? Created { get; set; }

        /// <summary>The MusicBrainz recording id from the file's tags (OpenSubsonic), when it has one</summary>
        public string? MusicBrainzId { get; set; }

        /// <summary>The volume levelling tags in the file (OpenSubsonic), when it has them</summary>
        public NavidromeReplayGain? ReplayGain { get; set; }
    }

    public class NavidromeReplayGain
    {
        /// <summary>How many dB to turn the song up (or down, when negative) to reach ReplayGain's reference level</summary>
        public double? TrackGain { get; set; }
        public double? TrackPeak { get; set; }
    }

    public class NavidromeAlbum
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Artist { get; set; }
        public string? ArtistId { get; set; }
        public string? CoverArt { get; set; }
        public int SongCount { get; set; }
        public int Duration { get; set; }
        public int? Year { get; set; }
        public string? Genre { get; set; }

        /// <summary>Every genre the album is tagged with (OpenSubsonic); Genre holds only the first</summary>
        public NavidromeItemGenre[] Genres { get; set; } = [];

        public int? PlayCount { get; set; }
        public DateTime? Created { get; set; }
        public DateTime? Starred { get; set; }

        /// <summary>When the album was last played (OpenSubsonic, Navidrome fills it in)</summary>
        public DateTime? Played { get; set; }

        public NavidromeSong[] Song { get; set; } = [];
    }

    public class NavidromeAlbumList
    {
        public NavidromeAlbum[] Album { get; set; } = [];
    }

    public class NavidromeArtist
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string? CoverArt { get; set; }
        public int AlbumCount { get; set; }
        public DateTime? Starred { get; set; }
        public NavidromeAlbum[] Album { get; set; } = [];
    }

    public class NavidromeArtistIndexes
    {
        public NavidromeArtistIndex[] Index { get; set; } = [];
    }

    public class NavidromeArtistIndex
    {
        public string Name { get; set; } = "";
        public NavidromeArtist[] Artist { get; set; } = [];
    }

    public class NavidromeSearchResult
    {
        public NavidromeArtist[] Artist { get; set; } = [];
        public NavidromeAlbum[] Album { get; set; } = [];
        public NavidromeSong[] Song { get; set; } = [];
    }

    public class NavidromeSongList
    {
        public NavidromeSong[] Song { get; set; } = [];
    }

    public class NavidromeScanStatus
    {
        public bool Scanning { get; set; }
        public int Count { get; set; }

        /// <summary>When the last scan finished, as Navidrome writes it: only compared, to see whether there's been another</summary>
        public string? LastScan { get; set; }
    }
}
