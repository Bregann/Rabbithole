using Hangfire;
using Rabbithole.Domain.Interfaces.Helpers.ProjectMonitor;

namespace Rabbithole.Domain.Helpers.Startup
{
    public class HangfireJobSetup
    {
        public static void SetupRecurringJobs()
        {
            RecurringJob.AddOrUpdate<IProjectMonitorClient>("ProjectMonitorHeartbeat", client => client.SendHeartbeat(), Cron.Minutely);
        }
    }
}
