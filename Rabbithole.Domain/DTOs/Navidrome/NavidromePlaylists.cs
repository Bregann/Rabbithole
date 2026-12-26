namespace Rabbithole.Domain.DTOs.Navidrome
{
    public class NavidromePlaylist
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Comment { get; set; }
        public string? Owner { get; set; }
        public bool Public { get; set; }
        public int SongCount { get; set; }
        public int Duration { get; set; }
        public string? CoverArt { get; set; }
        public DateTime? Created { get; set; }
        public DateTime? Changed { get; set; }
        public NavidromeSong[] Entry { get; set; } = [];
    }

    public class NavidromePlaylistList
    {
        public NavidromePlaylist[] Playlist { get; set; } = [];
    }

    public class NavidromePlayQueue
    {
        /// <summary>Id of the current song</summary>
        public string? Current { get; set; }

        /// <summary>Position in the current song, in milliseconds</summary>
        public long? Position { get; set; }

        /// <summary>When the queue was last saved, by any device</summary>
        public DateTime? Changed { get; set; }

        public NavidromeSong[] Entry { get; set; } = [];
    }
}
