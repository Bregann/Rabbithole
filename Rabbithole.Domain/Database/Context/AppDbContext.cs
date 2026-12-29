using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Models;

namespace Rabbithole.Domain.Database.Context
{
    public partial class AppDbContext(DbContextOptions options) : DbContext(options), IDataProtectionKeyContext
    {
        public DbSet<EnvironmentalSetting> EnvironmentalSettings { get; set; } = null!;
        public DbSet<User> Users { get; set; } = null!;
        public DbSet<UserRefreshToken> UserRefreshTokens { get; set; } = null!;
        public DbSet<RecentPlay> RecentPlays { get; set; } = null!;
        public DbSet<MusicRequest> MusicRequests { get; set; } = null!;
        public DbSet<YouTubeDownload> YouTubeDownloads { get; set; } = null!;
        public DbSet<Listen> Listens { get; set; } = null!;
        public DbSet<BlockedItem> BlockedItems { get; set; } = null!;
        public DbSet<PodcastFeed> PodcastFeeds { get; set; } = null!;
        public DbSet<PodcastFeedImage> PodcastFeedImages { get; set; } = null!;
        public DbSet<PodcastEpisode> PodcastEpisodes { get; set; } = null!;
        public DbSet<PodcastSubscription> PodcastSubscriptions { get; set; } = null!;
        public DbSet<PodcastEpisodeProgress> PodcastEpisodeProgress { get; set; } = null!;
        public DbSet<Audiobook> Audiobooks { get; set; } = null!;
        public DbSet<AudiobookFile> AudiobookFiles { get; set; } = null!;
        public DbSet<AudiobookChapter> AudiobookChapters { get; set; } = null!;
        public DbSet<AudiobookCover> AudiobookCovers { get; set; } = null!;
        public DbSet<AudiobookProgress> AudiobookProgress { get; set; } = null!;
        public DbSet<AudiobookUpload> AudiobookUploads { get; set; } = null!;
        public DbSet<AudiobookUploadFile> AudiobookUploadFiles { get; set; } = null!;
        public DbSet<StationClip> StationClips { get; set; } = null!;
        public DbSet<StationClipAudio> StationClipAudio { get; set; } = null!;
        public DbSet<SongLoudness> SongLoudness { get; set; } = null!;

        /// <summary>ASP.NET Data Protection keys, kept here so encrypted Navidrome passwords survive container rebuilds</summary>
        public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;
    }
}
