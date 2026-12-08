namespace Rabbithole.Domain.DTOs.Navidrome
{
    /// <summary>The "type" values of getAlbumList2 that Rabbithole uses</summary>
    public static class NavidromeAlbumListType
    {
        public const string Newest = "newest";
        public const string Recent = "recent";
        public const string Frequent = "frequent";
        public const string AlphabeticalByName = "alphabeticalByName";
        public const string Starred = "starred";

        /// <summary>Needs the "genre" parameter</summary>
        public const string ByGenre = "byGenre";

        /// <summary>Needs "fromYear" and "toYear"; oldest first when fromYear is the smaller</summary>
        public const string ByYear = "byYear";
    }
}
