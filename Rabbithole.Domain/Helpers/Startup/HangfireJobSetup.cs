using Hangfire;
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

            // Catches ListenBrainz accounts linked before the wrap-up existed, and imports that failed
            RecurringJob.AddOrUpdate<IListenImportService>("ImportListenBrainzListens", service => service.ImportPendingListens(), Cron.Daily(3));
            // YouTube changes often and old yt-dlp versions stop working, so it updates itself each night
            RecurringJob.AddOrUpdate<IYouTubeDownloadService>("UpdateYtDlp", service => service.UpdateYtDlp(), Cron.Daily(4));
        }
    }
}
