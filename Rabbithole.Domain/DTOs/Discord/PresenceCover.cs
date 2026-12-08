namespace Rabbithole.Domain.DTOs.Discord
{
    /// <summary>What a presence cover link opens: one cover, as one user, until it expires. Internal: kept in memory behind a short code</summary>
    public class PresenceCover
    {
        public required int UserId { get; init; }
        public required string CoverArtId { get; init; }
        public required DateTimeOffset ExpiresAt { get; init; }
    }
}
