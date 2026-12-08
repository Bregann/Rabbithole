using Moq;
using Rabbithole.Domain.DTOs.Slskd;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Slskd;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Requests;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Requests
{
    [TestFixture]
    public class SoulseekStatusServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<ISlskdClient> _slskdClient = null!;
        private SoulseekStatusService _soulseekStatusService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _slskdClient = MockFactory.CreateSlskdClient();
            _soulseekStatusService = new SoulseekStatusService(_slskdClient.Object);
        }

        [Test]
        public async Task GetStatus_WhenConnectedAndLoggedIn_ShouldBeConnectedWithTheServer()
        {
            // Act
            var result = await _soulseekStatusService.GetStatus();

            // Assert
            Assert.That(result.State, Is.EqualTo(SoulseekState.Connected));
            Assert.That(result.Server, Is.EqualTo("server.slsknet.org:2271"));
        }

        [Test]
        public async Task GetStatus_WhenNotConfigured_ShouldSayItIsNotSetUpWithoutAskingSlskd()
        {
            // Arrange
            var service = new SoulseekStatusService(MockFactory.CreateSlskdClient(isConfigured: false).Object);

            // Act
            var result = await service.GetStatus();

            // Assert
            Assert.That(result.State, Is.EqualTo(SoulseekState.NotConfigured));
            Assert.That(result.Server, Is.Null);
        }

        [TestCase(true, false, false, false, false)]
        [TestCase(false, true, false, false, false)]
        [TestCase(false, false, true, false, false)]
        [TestCase(false, false, false, true, false)]
        public async Task GetStatus_WhileConnectingOrLoggingIn_ShouldBeConnecting(bool isConnected, bool isConnecting, bool isLoggingIn, bool isTransitioning, bool isLoggedIn)
        {
            // Arrange
            _slskdClient.Setup(x => x.GetServerState()).ReturnsAsync(new SlskdServerState
            {
                IsConnected = isConnected,
                IsConnecting = isConnecting,
                IsLoggingIn = isLoggingIn,
                IsTransitioning = isTransitioning,
                IsLoggedIn = isLoggedIn
            });

            // Act
            var result = await _soulseekStatusService.GetStatus();

            // Assert
            Assert.That(result.State, Is.EqualTo(SoulseekState.Connecting));
            Assert.That(result.Server, Is.Null);
        }

        [Test]
        public async Task GetStatus_WhenDisconnected_ShouldBeDisconnected()
        {
            // Arrange
            _slskdClient.Setup(x => x.GetServerState()).ReturnsAsync(new SlskdServerState());

            // Act
            var result = await _soulseekStatusService.GetStatus();

            // Assert
            Assert.That(result.State, Is.EqualTo(SoulseekState.Disconnected));
        }

        [Test]
        public async Task GetStatus_WhenSlskdIsUnreachable_ShouldBeUnreachable()
        {
            // Arrange
            _slskdClient.Setup(x => x.GetServerState()).ThrowsAsync(new ExternalServiceException("Could not reach slskd (server)"));

            // Act
            var result = await _soulseekStatusService.GetStatus();

            // Assert
            Assert.That(result.State, Is.EqualTo(SoulseekState.Unreachable));
        }

        [Test]
        public async Task Reconnect_WhenSlskdAccepts_ShouldSucceed()
        {
            // Arrange
            _slskdClient.Setup(x => x.Connect()).ReturnsAsync(true);

            // Act
            var result = await _soulseekStatusService.Reconnect();

            // Assert
            Assert.That(result.Success, Is.True);
            _slskdClient.Verify(x => x.Connect(), Times.Once);
        }

        [Test]
        public async Task Reconnect_WhenNotConfigured_ShouldFail()
        {
            // Arrange
            var slskdClient = MockFactory.CreateSlskdClient(isConfigured: false);
            var service = new SoulseekStatusService(slskdClient.Object);

            // Act
            var result = await service.Reconnect();

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Soulseek isn't set up on this server"));
            slskdClient.Verify(x => x.Connect(), Times.Never);
        }

        [Test]
        public async Task Reconnect_WhenTheKeyIsReadOnly_ShouldFailAndSayWhy()
        {
            // Arrange
            _slskdClient.Setup(x => x.Connect()).ReturnsAsync(false);

            // Act
            var result = await _soulseekStatusService.Reconnect();

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("slskd's API key isn't allowed to reconnect it. Use slskd's primary key (SLSKD_API_KEY on the slskd container)"));
        }

        [Test]
        public async Task Reconnect_WhenSlskdIsUnreachable_ShouldThrow()
        {
            // Arrange
            _slskdClient.Setup(x => x.Connect()).ThrowsAsync(new ExternalServiceException("Could not reach slskd (connect)"));

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(_soulseekStatusService.Reconnect);
        }
    }
}
