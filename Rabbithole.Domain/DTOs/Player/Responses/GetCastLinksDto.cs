namespace Rabbithole.Domain.DTOs.Player.Responses
{
    public class GetCastLinksDto
    {
        /// <summary>One per requested song, in the same order</summary>
        public CastLinkItem[] Links { get; set; } = [];

        /// <summary>When the links stop working (UTC); ask again for songs that play after this</summary>
        public required DateTime ExpiresAt { get; set; }
    }

    public class CastLinkItem
    {
        public required string SongId { get; set; }

        /// <summary>A full URL a speaker can open with no sign-in</summary>
        public required string StreamUrl { get; set; }

        /// <summary>Null when the song has no cover</summary>
        public string? CoverArtUrl { get; set; }
    }
}
