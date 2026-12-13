namespace Rabbithole.Domain.DTOs.WrapUp
{
    /// <summary>What goes on the wrap-up's share image</summary>
    public class WrapUpImageContent
    {
        public required int Year { get; set; }

        /// <summary>False while the year is still going, so the image says "so far"</summary>
        public required bool IsFinished { get; set; }

        public required int Minutes { get; set; }

        /// <summary>Every play, counting repeats</summary>
        public required int ListenCount { get; set; }

        /// <summary>Most played first; only the first five are drawn</summary>
        public WrapUpImageEntry[] TopSongs { get; set; } = [];

        /// <summary>Most played first; only the first five are drawn</summary>
        public WrapUpImageEntry[] TopArtists { get; set; } = [];
    }
}
