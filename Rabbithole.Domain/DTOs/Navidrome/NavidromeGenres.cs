namespace Rabbithole.Domain.DTOs.Navidrome
{
    public class NavidromeGenreList
    {
        public NavidromeGenre[] Genre { get; set; } = [];
    }

    /// <summary>One genre from getGenres, with how much of the library is tagged with it</summary>
    public class NavidromeGenre
    {
        /// <summary>The genre's name (Subsonic calls it "value")</summary>
        public string Value { get; set; } = "";
        public int SongCount { get; set; }
        public int AlbumCount { get; set; }
    }

    /// <summary>One of an album's or song's genres (OpenSubsonic "genres", which can hold several)</summary>
    public class NavidromeItemGenre
    {
        public string Name { get; set; } = "";
    }
}
