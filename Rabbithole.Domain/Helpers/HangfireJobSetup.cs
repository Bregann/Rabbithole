using Hangfire;
using Rabbithole.Domain.Interfaces.Helpers;

namespace Rabbithole.Domain.Helpers
{
    public class HangfireJobSetup
    {
        public static void SetupRecurringJobs()
        {
            RecurringJob.AddOrUpdate<IProjectMonitorClient>("ProjectMonitorHeartbeat", client => client.SendHeartbeat(), Cron.Minutely);
        }
    }
}
