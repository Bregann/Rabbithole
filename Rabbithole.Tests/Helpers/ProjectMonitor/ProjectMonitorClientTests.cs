using Moq;
using Moq.Protected;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.ProjectMonitor;
using System.Net;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.ProjectMonitor
{
    [TestFixture]
    public class ProjectMonitorClientTests
    {
        [Test]
        public async Task SendHeartbeat_WithoutApiKey_ShouldNotSendRequest()
        {
            // Arrange
            var handler = MockFactory.CreateHttpMessageHandler();
            using var httpClient = new HttpClient(handler.Object);
            var client = new ProjectMonitorClient(httpClient, MockFactory.CreateEnvironmentalSettingHelper().Object);

            // Act
            await client.SendHeartbeat();

            // Assert
            handler.Protected().Verify("SendAsync", Times.Never(), ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>());
        }

        [Test]
        public async Task SendHeartbeat_WithApiKey_ShouldPostWithKeyHeader()
        {
            // Arrange
            var handler = MockFactory.CreateHttpMessageHandler();
            using var httpClient = new HttpClient(handler.Object);
            var settings = MockFactory.CreateEnvironmentalSettingHelper(new() { { EnvironmentalSettingEnum.ProjectMonitorApiKey, "monitor-key" } });
            var client = new ProjectMonitorClient(httpClient, settings.Object);

            // Act
            await client.SendHeartbeat();

            // Assert
            handler.Protected().Verify("SendAsync", Times.Once(),
                ItExpr.Is<HttpRequestMessage>(r => r.Method == HttpMethod.Post && r.Headers.GetValues("X-ProjectMonitor-ApiKey").Single() == "monitor-key"),
                ItExpr.IsAny<CancellationToken>());
        }

        [Test]
        public async Task SendHeartbeat_WhenRejected_ShouldNotThrow()
        {
            // Arrange
            var handler = MockFactory.CreateHttpMessageHandler(HttpStatusCode.Unauthorized);
            using var httpClient = new HttpClient(handler.Object);
            var settings = MockFactory.CreateEnvironmentalSettingHelper(new() { { EnvironmentalSettingEnum.ProjectMonitorApiKey, "monitor-key" } });
            var client = new ProjectMonitorClient(httpClient, settings.Object);

            // Act & Assert
            await Assert.DoesNotThrowAsync(client.SendHeartbeat);
        }
    }
}
