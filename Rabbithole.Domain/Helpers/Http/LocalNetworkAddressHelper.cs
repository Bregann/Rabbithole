using Rabbithole.Domain.Interfaces.Helpers.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Rabbithole.Domain.Helpers.Http
{
    public class LocalNetworkAddressHelper : ILocalNetworkAddressHelper
    {
        public string? GetLanAddress()
        {
            // The adapter that routes to the outside world (has a gateway), so virtual adapters (WSL, Docker, VPNs) are skipped
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(x => x.OperationalStatus == OperationalStatus.Up && x.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .Select(x => x.GetIPProperties())
                .Where(x => x.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork))
                .SelectMany(x => x.UnicastAddresses)
                .Select(x => x.Address)
                .FirstOrDefault(x => x.AddressFamily == AddressFamily.InterNetwork)
                ?.ToString();
        }
    }
}
