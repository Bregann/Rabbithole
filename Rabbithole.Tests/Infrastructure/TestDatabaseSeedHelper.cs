using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.Enums;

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

        public static async Task SeedEnvironmentalSetting(AppDbContext context, EnvironmentalSettingEnum key, string value)
        {
            context.EnvironmentalSettings.Add(new EnvironmentalSetting
            {
                Key = key.ToString(),
                Value = value
            });

            await context.SaveChangesAsync();
        }

        /// <summary>One listen in the history; the song, album and artist ids are only set when given</summary>
        public static async Task<Listen> SeedListen(AppDbContext context, int userId, DateTime listenedAt, string title = "Harbour Lights", string artistName = "The Lowlands",
            string? albumName = "Paper Moons", int? durationSeconds = 180, ListenSource source = ListenSource.Rabbithole, string? songId = null, string? albumId = null, string? artistId = null)
        {
            var listen = new Listen
            {
                UserId = userId,
                ListenedAt = DateTime.SpecifyKind(listenedAt, DateTimeKind.Utc),
                Source = source,
                Title = title,
                ArtistName = artistName,
                AlbumName = albumName,
                DurationSeconds = durationSeconds,
                SongId = songId,
                AlbumId = albumId,
                ArtistId = artistId
            };

            context.Listens.Add(listen);
            await context.SaveChangesAsync();
            return listen;
        }
    }
}
