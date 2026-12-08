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
        public DbSet<PlaylistPlay> PlaylistPlays { get; set; } = null!;
        public DbSet<MusicRequest> MusicRequests { get; set; } = null!;
        public DbSet<YouTubeDownload> YouTubeDownloads { get; set; } = null!;
        public DbSet<BlockedItem> BlockedItems { get; set; } = null!;

        /// <summary>ASP.NET Data Protection keys, kept here so encrypted Navidrome passwords survive container rebuilds</summary>
        public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;
    }
}
