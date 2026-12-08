using Hangfire;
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
        }
    }
}
