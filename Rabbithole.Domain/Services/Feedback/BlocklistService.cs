using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Feedback;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Api.Feedback;
using Rabbithole.Domain.Interfaces.Helpers.Auth;

namespace Rabbithole.Domain.Services.Feedback
{
    public class BlocklistService(AppDbContext context, ICurrentUserHelper currentUserHelper) : IBlocklistService
    {
        public async Task<Blocklist> GetBlocklist()
        {
            var userId = currentUserHelper.UserId;
            var items = await context.BlockedItems
                .Where(x => x.UserId == userId)
                .Select(x => new { x.Kind, x.NavidromeId, x.MatchKey })
                .ToArrayAsync();

            var songs = items.Where(x => x.Kind == BlockedItemKind.Song).ToArray();
            var artists = items.Where(x => x.Kind == BlockedItemKind.Artist).ToArray();

            return new Blocklist
            {
                SongIds = [.. songs.Select(x => x.NavidromeId)],
                SongKeys = [.. songs.Select(x => x.MatchKey)],
                ArtistIds = [.. artists.Select(x => x.NavidromeId)],
                ArtistNames = [.. artists.Select(x => x.MatchKey)]
            };
        }
    }
}
