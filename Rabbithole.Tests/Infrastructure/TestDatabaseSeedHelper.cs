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

        public static async Task<PodcastFeed> SeedPodcast(AppDbContext context, string title = "Test Podcast", string feedUrl = "https://feeds.example.com/test.xml", string? imageUrl = null)
        {
            var feed = new PodcastFeed
            {
                FeedUrl = feedUrl,
                Title = title,
                Author = "Test Author",
                ImageUrl = imageUrl,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                LastRefreshedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            context.PodcastFeeds.Add(feed);
            await context.SaveChangesAsync();
            return feed;
        }

        public static async Task<PodcastEpisode> SeedPodcastEpisode(AppDbContext context, int podcastId, string guid, DateTime publishedAt, int durationSeconds = 1800, string? description = null)
        {
            var episode = new PodcastEpisode
            {
                PodcastFeedId = podcastId,
                Guid = guid,
                Title = $"Episode {guid}",
                Description = description,
                PublishedAt = publishedAt,
                DurationSeconds = durationSeconds,
                AudioUrl = $"https://media.example.com/{guid}.mp3",
                ContentType = "audio/mpeg"
            };

            context.PodcastEpisodes.Add(episode);
            await context.SaveChangesAsync();
            return episode;
        }

        public static async Task SeedPodcastSubscription(AppDbContext context, int userId, int podcastId)
        {
            context.PodcastSubscriptions.Add(new PodcastSubscription { UserId = userId, PodcastFeedId = podcastId, SubscribedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) });
            await context.SaveChangesAsync();
        }

        public static async Task SeedEpisodeProgress(AppDbContext context, int userId, int episodeId, int positionSeconds, bool isPlayed, DateTime updatedAt)
        {
            context.PodcastEpisodeProgress.Add(new PodcastEpisodeProgress { UserId = userId, PodcastEpisodeId = episodeId, PositionSeconds = positionSeconds, IsPlayed = isPlayed, UpdatedAt = updatedAt });
            await context.SaveChangesAsync();
        }

        public static async Task SeedPodcastImage(AppDbContext context, int podcastId, int size, byte[] data)
        {
            context.PodcastFeedImages.Add(new PodcastFeedImage { PodcastFeedId = podcastId, Size = size, Data = data, ContentType = "image/jpeg" });
            await context.SaveChangesAsync();
        }
    }
}
