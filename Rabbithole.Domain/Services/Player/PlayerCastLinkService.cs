using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.DTOs.Player.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Api.Player;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Http;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Player
{
    /// <summary>
    /// Builds the links a speaker plays from. They point at the address the app reached the API on, which the
    /// speaker on the same network can reach too, so no address has to be configured
    /// </summary>
    public class PlayerCastLinkService(ICastLinkProtector castLinkProtector, ICurrentUserHelper currentUserHelper, IRequestUrlHelper requestUrlHelper, TimeProvider timeProvider) : IPlayerCastLinkService
    {
        /// <summary>Long enough for a long queue loaded into a speaker in one go</summary>
        public static readonly TimeSpan LinkLifetime = TimeSpan.FromHours(24);

        public const int MaxSongs = 200;

        public Result<GetCastLinksDto> GetCastLinks(GetCastLinksRequest request)
        {
            if (request.Songs.Length == 0 || request.Songs.Length > MaxSongs)
            {
                return Result.Fail<GetCastLinksDto>($"Choose between 1 and {MaxSongs} songs to cast");
            }

            if (request.Songs.Any(x => string.IsNullOrWhiteSpace(x.SongId)))
            {
                return Result.Fail<GetCastLinksDto>("Every song needs an id");
            }

            var expiresAt = timeProvider.GetUtcNow() + LinkLifetime;
            var baseUrl = requestUrlHelper.GetBaseUrl();
            var userId = currentUserHelper.UserId;

            string Link(string action, CastLinkKind kind, string id)
            {
                var token = castLinkProtector.Protect(new CastLink { UserId = userId, Kind = kind, Id = id, Quality = request.Quality }, expiresAt);
                return $"{baseUrl}/api/Player/{action}?token={Uri.EscapeDataString(token)}";
            }

            return Result.Ok(new GetCastLinksDto
            {
                ExpiresAt = expiresAt.UtcDateTime,
                Links = request.Songs.Select(x => new CastLinkItem
                {
                    SongId = x.SongId,
                    StreamUrl = Link("CastStream", CastLinkKind.Stream, x.SongId),
                    CoverArtUrl = string.IsNullOrWhiteSpace(x.CoverArtId) ? null : Link("CastCoverArt", CastLinkKind.CoverArt, x.CoverArtId)
                }).ToArray()
            });
        }
    }
}
