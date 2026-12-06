using Rabbithole.Domain.Helpers.Http;
using System.Net;
using System.Net.Sockets;

namespace Rabbithole.Tests.Helpers.Http
{
    [TestFixture]
    public class LocalNetworkAddressHelperTests
    {
        [Test]
        public void GetLanAddress_ShouldReturnNullOrAnIpv4AddressThatIsNotLoopback()
        {
            // Act: depends on the machine's network, so only the shape of the answer can be checked
            var address = new LocalNetworkAddressHelper().GetLanAddress();

            // Assert
            if (address != null)
            {
                var parsed = IPAddress.Parse(address);
                Assert.That(parsed.AddressFamily, Is.EqualTo(AddressFamily.InterNetwork));
                Assert.That(IPAddress.IsLoopback(parsed), Is.False);
            }
        }
    }
}
