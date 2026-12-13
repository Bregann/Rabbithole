namespace Rabbithole.Domain.DTOs.Home
{
    /// <summary>How many albums and artists the library has, kept between Home loads (see HomeService)</summary>
    public class LibraryCounts
    {
        public required int AlbumCount { get; init; }
        public required int ArtistCount { get; init; }
    }
}
