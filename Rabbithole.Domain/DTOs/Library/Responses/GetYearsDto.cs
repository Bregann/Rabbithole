namespace Rabbithole.Domain.DTOs.Library.Responses
{
    public class GetYearsDto
    {
        /// <summary>Newest decade first. Albums with no release year are left out</summary>
        public YearsDecadeItem[] Decades { get; set; } = [];
    }

    public class YearsDecadeItem
    {
        /// <summary>The decade's first year, e.g. 1990 for the 1990s</summary>
        public required int Decade { get; set; }

        public required int AlbumCount { get; set; }

        /// <summary>Covers of the decade's most played albums, for the decade's tile</summary>
        public string[] CoverArtIds { get; set; } = [];

        /// <summary>Only the years that have albums, oldest first</summary>
        public YearsYearItem[] Years { get; set; } = [];
    }

    public class YearsYearItem
    {
        public required int Year { get; set; }
        public required int AlbumCount { get; set; }
    }
}
