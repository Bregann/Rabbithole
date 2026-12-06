using Microsoft.AspNetCore.Http;
using Rabbithole.Domain.Interfaces.Helpers.Http;
using System.Net;

namespace Rabbithole.Domain.Helpers.Http
{
    public class RequestUrlHelper(IHttpContextAccessor httpContextAccessor, ILocalNetworkAddressHelper localNetworkAddressHelper) : IRequestUrlHelper
    {
        // Only called while handling a request, so a missing context is a bug rather than a user error
        public string GetBaseUrl()
        {
            var request = httpContextAccessor.HttpContext?.Request
                ?? throw new InvalidOperationException("No request to take the API's address from");

            return $"{request.Scheme}://{ReachableHost(request.Host)}{request.PathBase}".TrimEnd('/');
        }

        /// <summary>
        /// A phone developing over USB (adb reverse) reaches the API on localhost, which other devices (a speaker
        /// fetching a cast link) would take to mean themselves, so use this machine's network address instead.
        /// Behind the proxy the host is the public name, so this only matters in development
        /// </summary>
        private HostString ReachableHost(HostString host)
        {
            var isLoopback = host.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || (IPAddress.TryParse(host.Host, out var address) && IPAddress.IsLoopback(address));

            if (!isLoopback)
            {
                return host;
            }

            var lanAddress = localNetworkAddressHelper.GetLanAddress();

            if (lanAddress == null)
            {
                return host;
            }

            return host.Port.HasValue ? new HostString(lanAddress, host.Port.Value) : new HostString(lanAddress);
        }
    }
}
