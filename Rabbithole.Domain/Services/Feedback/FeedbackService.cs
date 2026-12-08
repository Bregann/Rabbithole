using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Feedback.Requests;
using Rabbithole.Domain.DTOs.Feedback.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Feedback;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Feedback
{
    /// <summary>"Not for me": songs and artists radio, shuffle and Discover leave out for this user</summary>
    public class FeedbackService(AppDbContext context, INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper, TimeProvider timeProvider)
        : IFeedbackService
    {
        public async Task<GetBlockedDto> GetBlocked()
        {
            var userId = currentUserHelper.UserId;

            return new GetBlockedDto
            {
                Items = await context.BlockedItems
                    .Where(x => x.UserId == userId)
                    .OrderByDescending(x => x.CreatedAt)
                    .ThenByDescending(x => x.Id)
                    .Select(x => new NotForMeItem
                    {
                        Id = x.Id,
                        Kind = x.Kind,
                        NavidromeId = x.NavidromeId,
                        Name = x.Name,
                        ArtistName = x.ArtistName,
                        CreatedAt = x.CreatedAt
                    })
                    .ToArrayAsync()
            };
        }

        /// <summary>Blocking a song twice is fine: it's already in the list</summary>
        public async Task<Result> BlockSong(BlockSongRequest request)
        {
            var credentials = await currentUserHelper.GetCredentials();
            var song = await navidromeClient.GetSong(credentials, request.SongId);

            if (song == null)
            {
                return Result.NotFoundFail("Song not found");
            }

            await Add(BlockedItemKind.Song, song.Id, song.Title, song.Artist, BlocklistExtensions.ToSongMatchKey(song.Artist, song.Title));
            return Result.Ok();
        }

        public async Task<Result> BlockArtist(BlockArtistRequest request)
        {
            var credentials = await currentUserHelper.GetCredentials();
            var artist = await navidromeClient.GetArtist(credentials, request.ArtistId);

            if (artist == null)
            {
                return Result.NotFoundFail("Artist not found");
            }

            await Add(BlockedItemKind.Artist, artist.Id, artist.Name, null, artist.Name.NormaliseArtistName());
            return Result.Ok();
        }

        public async Task<Result> Unblock(UnblockRequest request)
        {
            var userId = currentUserHelper.UserId;
            var removed = await context.BlockedItems.Where(x => x.Id == request.BlockedItemId && x.UserId == userId).ExecuteDeleteAsync();

            return removed == 0 ? Result.NotFoundFail("That's not in your Not for me list") : Result.Ok();
        }

        private async Task Add(BlockedItemKind kind, string navidromeId, string name, string? artistName, string matchKey)
        {
            var userId = currentUserHelper.UserId;

            if (await context.BlockedItems.AnyAsync(x => x.UserId == userId && x.Kind == kind && x.NavidromeId == navidromeId))
            {
                return;
            }

            await context.BlockedItems.AddAsync(new BlockedItem
            {
                UserId = userId,
                Kind = kind,
                NavidromeId = navidromeId,
                Name = Truncate(name, 500),
                ArtistName = artistName == null ? null : Truncate(artistName, 500),
                MatchKey = Truncate(matchKey, 1000),
                CreatedAt = timeProvider.GetUtcNow().UtcDateTime
            });

            await context.SaveChangesAsync();
            Log.Information($"[Feedback] User {userId} marked {kind} {navidromeId} ({name}) as not for them");
        }

        private static string Truncate(string value, int length) => value.Length <= length ? value : value[..length];
    }
}
