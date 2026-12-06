using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Player
{
    /// <summary>
    /// What a signed cast link grants: one song's stream (or one cover) as one user. Internal: it travels inside the
    /// link's token, never as JSON from the API
    /// </summary>
    public class CastLink
    {
        public required int UserId { get; init; }
        public required CastLinkKind Kind { get; init; }

        /// <summary>The song id for a stream, the cover art id for a cover</summary>
        public required string Id { get; init; }

        public required StreamQuality Quality { get; init; }
    }
}
