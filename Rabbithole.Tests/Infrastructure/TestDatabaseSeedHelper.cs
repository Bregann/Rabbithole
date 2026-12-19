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

        public static async Task SeedRecentPlay(AppDbContext context, int userId, RecentlyPlayedKind kind, string itemId, string name, DateTime playedAt)
        {
            context.RecentPlays.Add(new RecentPlay
            {
                UserId = userId,
                Kind = kind,
                ItemId = itemId,
                Name = name,
                Subtitle = kind.ToString(),
                PlayedAt = playedAt
            });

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

        /// <summary>A book with one file per duration, in order (file ids follow), and no chapters until a test adds them</summary>
        public static async Task<Audiobook> SeedAudiobook(AppDbContext context, string title = "Test Book", string? author = "Test Author", string? folderPath = null,
            params int[] fileDurations)
        {
            var durations = fileDurations.Length == 0 ? [600] : fileDurations;
            var book = new Audiobook
            {
                FolderPath = folderPath ?? $"{author ?? "Unknown"}/{title}",
                Title = title,
                Author = author,
                DurationSeconds = durations.Sum(),
                Signature = "signature",
                AddedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                ScannedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                Files = durations.Select((x, i) => new AudiobookFile
                {
                    Index = i,
                    RelativePath = $"{folderPath ?? $"{author ?? "Unknown"}/{title}"}/{i + 1:00}.mp3",
                    Title = $"Part {i + 1}",
                    DurationSeconds = x,
                    ContentType = "audio/mpeg",
                    SizeBytes = 1000
                }).ToList()
            };

            context.Audiobooks.Add(book);
            await context.SaveChangesAsync();
            return book;
        }

        public static async Task SeedAudiobookChapter(AppDbContext context, int audiobookId, int index, string title, int fileIndex, double startSeconds, double durationSeconds)
        {
            context.AudiobookChapters.Add(new AudiobookChapter
            {
                AudiobookId = audiobookId,
                Index = index,
                Title = title,
                FileIndex = fileIndex,
                StartSeconds = startSeconds,
                DurationSeconds = durationSeconds
            });

            await context.SaveChangesAsync();
        }

        public static async Task SeedAudiobookProgress(AppDbContext context, int userId, int audiobookId, int fileIndex, int positionSeconds, bool isFinished, DateTime updatedAt)
        {
            context.AudiobookProgress.Add(new AudiobookProgress
            {
                UserId = userId,
                AudiobookId = audiobookId,
                FileIndex = fileIndex,
                PositionSeconds = positionSeconds,
                IsFinished = isFinished,
                UpdatedAt = updatedAt
            });

            await context.SaveChangesAsync();
        }

        public static async Task SeedAudiobookCover(AppDbContext context, int audiobookId, int size, byte[] data)
        {
            context.AudiobookCovers.Add(new AudiobookCover { AudiobookId = audiobookId, Size = size, Data = data, ContentType = "image/jpeg" });
            await context.SaveChangesAsync();
        }

        /// <summary>A host clip; a ready one gets a few bytes of audio</summary>
        public static async Task<StationClip> SeedStationClip(AppDbContext context, StationSegment segment = StationSegment.Bit, string subject = "weather",
            StationClipStatus status = StationClipStatus.Ready, string voiceId = "voice-1", string? text = "Sunny in the kitchen", DateTime? statusChangedAt = null,
            byte[]? audio = null)
        {
            var at = statusChangedAt ?? DateTime.UtcNow;
            var clip = new StationClip
            {
                Segment = segment,
                Subject = subject,
                SubjectName = subject,
                VoiceId = voiceId,
                Text = text,
                Status = status,
                DurationSeconds = 6,
                CreatedAt = at,
                StatusChangedAt = at
            };

            context.StationClips.Add(clip);
            await context.SaveChangesAsync();

            if (status == StationClipStatus.Ready)
            {
                context.StationClipAudio.Add(new StationClipAudio { StationClipId = clip.Id, Data = audio ?? [1, 2, 3, 4, 5, 6, 7, 8], ContentType = "audio/mpeg" });
                await context.SaveChangesAsync();
            }

            return clip;
        }
    }
}
