using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Serilog;

namespace Rabbithole.Domain.Helpers.Navidrome
{
    public class LibraryScanHelper(INavidromeClient navidromeClient, IUserCredentialsHelper userCredentialsHelper, TimeProvider timeProvider) : ILibraryScanHelper
    {
        /// <summary>A scan for changes takes seconds; a full one of a big library can take many minutes</summary>
        public static readonly TimeSpan ScanTimeout = TimeSpan.FromMinutes(10);

        /// <summary>How long Navidrome gets to notice the new files itself when the user can't start a scan</summary>
        public static readonly TimeSpan WatcherTimeout = TimeSpan.FromMinutes(2);

        private static readonly TimeSpan _checkInterval = TimeSpan.FromSeconds(2);

        public async Task<bool> ScanForNewFiles(int userId)
        {
            var credentials = await userCredentialsHelper.GetCredentials(userId);

            if (credentials == null)
            {
                return false;
            }

            var before = await navidromeClient.GetScanStatus(credentials);

            // Navidrome ignores a request to scan during a scan, and one that's already running may have passed the new files
            if (before.Scanning && !await WaitFor(credentials, x => !x.Scanning, ScanTimeout))
            {
                Log.Warning("[Navidrome] A scan has been running too long to start another for the new files");
                return false;
            }

            if (await navidromeClient.StartScan(credentials))
            {
                return await WaitFor(credentials, x => !x.Scanning, ScanTimeout);
            }

            Log.Information($"[Navidrome] {credentials.Username} isn't an admin so can't start a scan; waiting for Navidrome to notice the new files");
            return await WaitFor(credentials, x => !x.Scanning && x.LastScan != before.LastScan, WatcherTimeout);
        }

        private async Task<bool> WaitFor(NavidromeCredentials credentials, Func<NavidromeScanStatus, bool> isReady, TimeSpan timeout)
        {
            var giveUpAt = timeProvider.GetUtcNow() + timeout;

            while (!isReady(await navidromeClient.GetScanStatus(credentials)))
            {
                if (timeProvider.GetUtcNow() >= giveUpAt)
                {
                    return false;
                }

                await Task.Delay(_checkInterval, timeProvider);
            }

            return true;
        }
    }
}
