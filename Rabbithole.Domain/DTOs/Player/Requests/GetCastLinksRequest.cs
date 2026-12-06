using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Player.Requests
{
    public class GetCastLinksRequest
    {
        public CastLinkSongItem[] Songs { get; set; } = [];

        /// <summary>The quality the speaker should stream at</summary>
        public required StreamQuality Quality { get; set; }
    }

    public class CastLinkSongItem
    {
        public required string SongId { get; set; }
        public string? CoverArtId { get; set; }
    }
}
