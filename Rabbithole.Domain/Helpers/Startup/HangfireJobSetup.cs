using Hangfire;
using Rabbithole.Domain.Interfaces.Api.Podcasts;
using Rabbithole.Domain.Interfaces.Helpers.ProjectMonitor;

namespace Rabbithole.Domain.Helpers.Startup
{
    public class HangfireJobSetup
    {
        public static void SetupRecurringJobs()
        {
            RecurringJob.AddOrUpdate<IProjectMonitorClient>("ProjectMonitorHeartbeat", client => client.SendHeartbeat(), Cron.Minutely);
            RecurringJob.AddOrUpdate<IPodcastRefreshService>("PodcastRefresh", service => service.RefreshAllFeeds(), Cron.Hourly);
        }
    }
}
