using Hangfire;
using Rabbithole.Domain.Interfaces.Api.Audiobooks;
using Rabbithole.Domain.Interfaces.Api.Player;
using Rabbithole.Domain.Interfaces.Api.Podcasts;
using Rabbithole.Domain.Interfaces.Api.Requests;
using Rabbithole.Domain.Interfaces.Api.WrapUp;
using Rabbithole.Domain.Interfaces.Helpers.ProjectMonitor;

namespace Rabbithole.Domain.Helpers.Startup
{
    public class HangfireJobSetup
    {
        public static void SetupRecurringJobs()
        {
            RecurringJob.AddOrUpdate<IProjectMonitorClient>("ProjectMonitorHeartbeat", client => client.SendHeartbeat(), Cron.Minutely);
            RecurringJob.AddOrUpdate<IPodcastRefreshService>("PodcastRefresh", service => service.RefreshAllFeeds(), Cron.Hourly);
            // Books added to the folder show up within six hours, or straight away with "Scan now" on the Audiobooks page
            RecurringJob.AddOrUpdate<IAudiobookScanService>("AudiobookScan", service => service.ScanLibrary(), Cron.HourInterval(6));
            RecurringJob.AddOrUpdate<IAudiobookUploadCleanupService>("AudiobookUploadCleanup", service => service.CleanUpAbandonedUploads(), Cron.Hourly);

            // Catches ListenBrainz accounts linked before the wrap-up existed, and imports that failed
            RecurringJob.AddOrUpdate<IListenImportService>("ImportListenBrainzListens", service => service.ImportPendingListens(), Cron.Daily(3));
            // YouTube changes often and old yt-dlp versions stop working, so it updates itself each night
            RecurringJob.AddOrUpdate<IYouTubeDownloadService>("UpdateYtDlp", service => service.UpdateYtDlp(), Cron.Daily(4));
            // Works through songs whose loudness isn't known yet, for part of each hour until they're all done
            RecurringJob.AddOrUpdate<ISongLoudnessService>("MeasureSongLoudness", service => service.MeasureLibrary(), Cron.Hourly(20));
        }
    }
}
