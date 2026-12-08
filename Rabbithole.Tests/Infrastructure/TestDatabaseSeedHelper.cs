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

        public static async Task<MusicRequest> SeedAlbumRequest(AppDbContext context, int userId, string foreignAlbumId, int lidarrAlbumId, DateTime requestedAt,
            string artistName = "Cinder Coast", string albumTitle = "Afterglow Avenue", int lidarrArtistId = 7)
        {
            var request = new MusicRequest
            {
                UserId = userId,
                Kind = RequestKind.Album,
                ArtistName = artistName,
                AlbumTitle = albumTitle,
                ForeignArtistId = $"artist-{artistName}",
                ForeignAlbumId = foreignAlbumId,
                LidarrArtistId = lidarrArtistId,
                LidarrAlbumId = lidarrAlbumId,
                RequestedAt = requestedAt
            };

            context.MusicRequests.Add(request);
            await context.SaveChangesAsync();
            return request;
        }

        public static async Task<MusicRequest> SeedArtistRequest(AppDbContext context, int userId, string foreignArtistId, int lidarrArtistId, DateTime requestedAt, string artistName = "Mara Lune")
        {
            var request = new MusicRequest
            {
                UserId = userId,
                Kind = RequestKind.Artist,
                ArtistName = artistName,
                ForeignArtistId = foreignArtistId,
                LidarrArtistId = lidarrArtistId,
                RequestedAt = requestedAt
            };

            context.MusicRequests.Add(request);
            await context.SaveChangesAsync();
            return request;
        }

        public static async Task<YouTubeDownload> SeedYouTubeDownload(
            AppDbContext context,
            int userId,
            string url = "https://www.youtube.com/watch?v=testVideo01",
            YouTubeDownloadStatus status = YouTubeDownloadStatus.Queued,
            int itemCount = 1,
            DateTime? requestedAt = null,
            string title = "Harbour Lights")
        {
            var download = new YouTubeDownload
            {
                UserId = userId,
                Url = url,
                Title = title,
                Channel = "The Lowlands",
                ItemCount = itemCount,
                Status = status,
                RequestedAt = requestedAt ?? new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            context.YouTubeDownloads.Add(download);
            await context.SaveChangesAsync();
            return download;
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
