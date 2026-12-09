using Rabbithole.Domain.Helpers.Http;
using System.Net;

namespace Rabbithole.Tests.Helpers.Http
{
    [TestFixture]
    public class PublicNetworkHandlerTests
    {
        [TestCase("1.1.1.1")]
        [TestCase("151.101.1.140")]
        [TestCase("172.32.0.1")]
        [TestCase("2606:4700:4700::1111")]
        public void IsPublicAddress_ForInternetAddresses_ShouldBeTrue(string address)
        {
            // Act & Assert
            Assert.That(PublicNetworkHandler.IsPublicAddress(IPAddress.Parse(address)), Is.True);
        }

        [TestCase("127.0.0.1")]
        [TestCase("10.0.0.5")]
        [TestCase("172.16.0.1")]
        [TestCase("172.31.255.255")]
        [TestCase("192.168.1.100")]
        [TestCase("169.254.169.254")]
        [TestCase("100.64.0.1")]
        [TestCase("0.0.0.0")]
        [TestCase("224.0.0.251")]
        [TestCase("255.255.255.255")]
        [TestCase("::1")]
        [TestCase("fe80::1")]
        [TestCase("fd12:3456::1")]
        [TestCase("::ffff:192.168.1.1")]
        public void IsPublicAddress_ForLocalAndReservedAddresses_ShouldBeFalse(string address)
        {
            // Act & Assert
            Assert.That(PublicNetworkHandler.IsPublicAddress(IPAddress.Parse(address)), Is.False);
        }

        [Test]
        public async Task Create_ShouldNotConnectToTheLocalNetwork()
        {
            // Arrange
            using var client = new HttpClient(PublicNetworkHandler.Create());

            // Act & Assert
            var ex = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync("http://127.0.0.1:9/"));
            Assert.That(ex!.Message, Does.Contain("isn't on the public internet"));
        }
    }
}
