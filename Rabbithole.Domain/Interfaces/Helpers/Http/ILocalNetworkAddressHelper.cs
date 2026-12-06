namespace Rabbithole.Domain.Interfaces.Helpers.Http
{
    public interface ILocalNetworkAddressHelper
    {
        /// <summary>This machine's IPv4 address on the home network (the one with a default gateway), or null if it has none</summary>
        string? GetLanAddress();
    }
}
