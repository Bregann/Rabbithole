using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Feedback.Responses
{
    /// <summary>Everything the user marked "Not for me", newest first</summary>
    public class GetBlockedDto
    {
        public NotForMeItem[] Items { get; set; } = [];
    }

    public class NotForMeItem
    {
        public required int Id { get; set; }
        public required BlockedItemKind Kind { get; set; }

        /// <summary>The song's or artist's Navidrome id, to open it</summary>
        public required string NavidromeId { get; set; }

        public required string Name { get; set; }

        /// <summary>A song's artist; null for an artist</summary>
        public string? ArtistName { get; set; }

        public required DateTime CreatedAt { get; set; }
    }
}
