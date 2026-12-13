using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Interfaces.Api.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Audiobooks;
using Serilog;

namespace Rabbithole.Domain.Services.Audiobooks
{
    public class AudiobookUploadCleanupService(AppDbContext context, IAudiobookUploadStore audiobookUploadStore, TimeProvider timeProvider) : IAudiobookUploadCleanupService
    {
        /// <summary>How long an upload can sit with no chunk arriving before its files are cleared away</summary>
        public static readonly TimeSpan AbandonedAfter = TimeSpan.FromDays(1);

        public async Task CleanUpAbandonedUploads()
        {
            if (!audiobookUploadStore.IsAvailable)
            {
                return;
            }

            var cutoff = timeProvider.GetUtcNow().UtcDateTime - AbandonedAfter;
            var abandoned = await context.AudiobookUploads
                .Where(x => x.CompletedAt == null && x.UpdatedAt < cutoff)
                .Select(x => new { x.Id, x.Title })
                .ToArrayAsync();

            foreach (var upload in abandoned)
            {
                audiobookUploadStore.DeleteStaging(upload.Id);
                await context.AudiobookUploads.Where(x => x.Id == upload.Id).ExecuteDeleteAsync();
                Log.Information($"[Audiobooks] Cleared away the unfinished upload of {upload.Title}");
            }
        }
    }
}
