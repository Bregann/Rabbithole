using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Http;
using Rabbithole.Domain.Interfaces.Helpers.Settings;

namespace Rabbithole.Domain.Helpers.Http
{
    /// <summary>
    /// The web app is served from its own address (rabbithole.bregan.me) and calls the API on another
    /// (rabbitholeapi.bregan.me), so the browser needs CORS to let it. Only the addresses in the WebAppUrl setting are
    /// allowed: CORS with credentials lets that origin act as the signed-in user. Read on each request, so a changed
    /// setting applies once the settings reload.
    /// </summary>
    public class AllowedOriginHelper(IEnvironmentalSettingHelper environmentalSettingHelper) : IAllowedOriginHelper
    {
        public bool IsAllowedOrigin(string origin)
        {
            var allowed = GetAllowedOrigins();
            return Uri.TryCreate(origin, UriKind.Absolute, out var uri) && allowed.Contains(OriginOf(uri));
        }

        public void EnsureConfigured()
        {
            if (GetAllowedOrigins().Count == 0)
            {
                throw new InvalidOperationException($"The {nameof(EnvironmentalSettingEnum.WebAppUrl)} setting needs the web app's address, e.g. https://rabbithole.bregan.me");
            }
        }

        private HashSet<string> GetAllowedOrigins()
        {
            var setting = environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.WebAppUrl);

            return setting
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) ? OriginOf(uri) : null)
                .OfType<string>()
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        // Scheme, host and port as a browser writes its Origin header (no path, no trailing slash, default port left out)
        private static string OriginOf(Uri uri) => uri.GetLeftPart(UriPartial.Authority).ToLowerInvariant();
    }
}
