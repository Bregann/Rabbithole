using System.Net;
using System.Net.Sockets;

namespace Rabbithole.Domain.Helpers.Http
{
    /// <summary>
    /// The HTTP handler for clients that fetch links people paste in (podcast feeds, and the audio and artwork they point
    /// to). It only connects to public internet addresses, so a feed can't be used to reach the API's own network: the
    /// database, Navidrome, the router. The address is checked when connecting, after DNS, so redirects and DNS tricks
    /// get the same check
    /// </summary>
    public static class PublicNetworkHandler
    {
        /// <summary>No proxy: the check has to see the address of the server itself, not a proxy's</summary>
        public static SocketsHttpHandler Create() => new()
        {
            ConnectCallback = Connect,
            UseProxy = false,
            AutomaticDecompression = DecompressionMethods.All,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5)
        };

        public static bool IsPublicAddress(IPAddress address)
        {
            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }

            if (IPAddress.IsLoopback(address))
            {
                return false;
            }

            if (address.AddressFamily == AddressFamily.InterNetwork)
            {
                var b = address.GetAddressBytes();
                return !(b[0] == 0                                    // "this" network
                    || b[0] == 10                                     // private
                    || (b[0] == 100 && b[1] >= 64 && b[1] <= 127)     // carrier-grade NAT
                    || (b[0] == 169 && b[1] == 254)                   // link-local
                    || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)      // private
                    || (b[0] == 192 && b[1] == 168)                   // private
                    || (b[0] == 192 && b[1] == 0 && b[2] == 0)        // IETF protocol assignments
                    || (b[0] == 198 && (b[1] == 18 || b[1] == 19))    // benchmarking
                    || b[0] >= 224);                                  // multicast, reserved, broadcast
            }

            if (address.AddressFamily == AddressFamily.InterNetworkV6)
            {
                var b = address.GetAddressBytes();
                return !(address.Equals(IPAddress.IPv6None)
                    || address.IsIPv6LinkLocal
                    || address.IsIPv6SiteLocal
                    || address.IsIPv6Multicast
                    || (b[0] & 0xFE) == 0xFC);                        // unique local (fc00::/7)
            }

            return false;
        }

        private static async ValueTask<Stream> Connect(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
        {
            var host = context.DnsEndPoint.Host;
            var addresses = IPAddress.TryParse(host, out var literal) ? [literal] : await Dns.GetHostAddressesAsync(host, cancellationToken);
            var allowed = addresses.Where(IsPublicAddress).ToArray();

            if (allowed.Length == 0)
            {
                throw new HttpRequestException($"{host} isn't on the public internet");
            }

            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };

            try
            {
                await socket.ConnectAsync(allowed, context.DnsEndPoint.Port, cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }
    }
}
