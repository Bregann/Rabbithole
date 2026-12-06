using Microsoft.AspNetCore.Http;
using Moq;
using Rabbithole.Domain.Helpers.Http;
using Rabbithole.Domain.Interfaces.Helpers.Http;

namespace Rabbithole.Tests.Helpers.Http
{
    [TestFixture]
    public class RequestUrlHelperTests
    {
        private static RequestUrlHelper CreateHelper(string scheme, string host, string pathBase = "", string? lanAddress = "192.168.1.10")
        {
            var request = new Mock<HttpRequest>();
            request.Setup(x => x.Scheme).Returns(scheme);
            request.Setup(x => x.Host).Returns(new HostString(host));
            request.Setup(x => x.PathBase).Returns(new PathString(pathBase));

            var context = new Mock<HttpContext>();
            context.Setup(x => x.Request).Returns(request.Object);

            var accessor = new Mock<IHttpContextAccessor>();
            accessor.Setup(x => x.HttpContext).Returns(context.Object);

            var localNetwork = new Mock<ILocalNetworkAddressHelper>();
            localNetwork.Setup(x => x.GetLanAddress()).Returns(lanAddress);

            return new RequestUrlHelper(accessor.Object, localNetwork.Object);
        }

        [Test]
        public void GetBaseUrl_ShouldReturnTheSchemeAndHostTheClientUsed()
        {
            // Arrange
            var helper = CreateHelper("https", "rabbitholeapi.example.com");

            // Act
            var baseUrl = helper.GetBaseUrl();

            // Assert
            Assert.That(baseUrl, Is.EqualTo("https://rabbitholeapi.example.com"));
        }

        [Test]
        public void GetBaseUrl_WhenThereIsAPortAndPathBase_ShouldKeepThem()
        {
            // Arrange
            var helper = CreateHelper("http", "192.168.1.10:5070", "/rabbithole");

            // Act
            var baseUrl = helper.GetBaseUrl();

            // Assert
            Assert.That(baseUrl, Is.EqualTo("http://192.168.1.10:5070/rabbithole"));
        }

        [TestCase("localhost:5070")]
        [TestCase("127.0.0.1:5070")]
        [TestCase("[::1]:5070")]
        public void GetBaseUrl_WhenReachedOnLoopback_ShouldUseTheMachinesNetworkAddress(string host)
        {
            // Arrange
            var helper = CreateHelper("http", host, lanAddress: "192.168.1.10");

            // Act
            var baseUrl = helper.GetBaseUrl();

            // Assert
            Assert.That(baseUrl, Is.EqualTo("http://192.168.1.10:5070"));
        }

        [Test]
        public void GetBaseUrl_WhenReachedOnLoopbackWithNoNetwork_ShouldKeepTheLoopbackAddress()
        {
            // Arrange
            var helper = CreateHelper("http", "localhost:5070", lanAddress: null);

            // Act
            var baseUrl = helper.GetBaseUrl();

            // Assert
            Assert.That(baseUrl, Is.EqualTo("http://localhost:5070"));
        }

        [Test]
        public void GetBaseUrl_WhenThereIsNoRequest_ShouldThrow()
        {
            // Arrange
            var helper = new RequestUrlHelper(new Mock<IHttpContextAccessor>().Object, new Mock<ILocalNetworkAddressHelper>().Object);

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => helper.GetBaseUrl());
        }
    }
}
