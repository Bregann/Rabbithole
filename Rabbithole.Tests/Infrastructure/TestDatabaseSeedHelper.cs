using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Infrastructure
{
    public class TestDatabaseSeedHelper
    {
        public static async Task<User> SeedTestUser(AppDbContext context, string username = "testuser", bool isAdmin = false, string? listenBrainzUsername = null)
        {
            var user = new User
            {
                Username = username,
                EncryptedPassword = "encrypted-test-password",
                IsAdmin = isAdmin,
                ListenBrainzUsername = listenBrainzUsername,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                LastLoginAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            context.Users.Add(user);
            await context.SaveChangesAsync();
            return user;
        }

        public static async Task<UserRefreshToken> SeedRefreshToken(AppDbContext context, int userId, string token, DateTime expiresAt, bool isRevoked = false)
        {
            var refreshToken = new UserRefreshToken
            {
                Token = token,
                UserId = userId,
                ExpiresAt = expiresAt,
                IsRevoked = isRevoked
            };

            context.UserRefreshTokens.Add(refreshToken);
            await context.SaveChangesAsync();
            return refreshToken;
        }

        public static async Task SeedPlaylistPlay(AppDbContext context, int userId, string playlistId, DateTime playedAt)
        {
            context.PlaylistPlays.Add(new PlaylistPlay { UserId = userId, PlaylistId = playlistId, PlayedAt = playedAt });
            await context.SaveChangesAsync();
        }

        public static async Task<BlockedItem> SeedBlockedItem(
            AppDbContext context,
            int userId,
            BlockedItemKind kind,
            string navidromeId,
            string name,
            string? artistName = null,
            DateTime? createdAt = null)
        {
            var item = new BlockedItem
            {
                UserId = userId,
                Kind = kind,
                NavidromeId = navidromeId,
                Name = name,
                ArtistName = artistName,
                MatchKey = kind == BlockedItemKind.Song ? BlocklistExtensions.ToSongMatchKey(artistName, name) : name.NormaliseArtistName(),
                CreatedAt = createdAt ?? new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            context.BlockedItems.Add(item);
            await context.SaveChangesAsync();
            return item;
        }

        public static async Task SeedEnvironmentalSetting(AppDbContext context, EnvironmentalSettingEnum key, string value)
        {
            context.EnvironmentalSettings.Add(new EnvironmentalSetting
            {
                Key = key.ToString(),
                Value = value
            });

            await context.SaveChangesAsync();
        }
    }
}
