using Rabbithole.Domain.MockSlskd;
using Rabbithole.Tests.Infrastructure;

namespace Rabbithole.Tests.MockSlskd
{
    [TestFixture]
    public class MockSlskdClientTests
    {
        private TestTimeProvider _timeProvider = null!;
        private MockSlskdClient _client = null!;

        [SetUp]
        public void SetUp()
        {
            _timeProvider = new TestTimeProvider(new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero));
            _client = new MockSlskdClient(_timeProvider);
        }

        [Test]
        public async Task GetServerState_ShouldStartConnected()
        {
            // Act
            var state = await _client.GetServerState();

            // Assert
            Assert.That(state.IsConnected, Is.True);
            Assert.That(state.IsLoggedIn, Is.True);
            Assert.That(state.Address, Is.Not.Null);
        }

        [Test]
        public async Task GetServerState_AfterAMinute_ShouldDropTheConnection()
        {
            // Arrange
            _timeProvider.Advance(MockSlskdClient.ConnectedFor + TimeSpan.FromSeconds(1));

            // Act
            var state = await _client.GetServerState();

            // Assert
            Assert.That(state.IsConnected, Is.False);
            Assert.That(state.IsConnecting, Is.False);
        }

        [Test]
        public async Task Connect_ShouldConnectAgainAfterAMoment()
        {
            // Arrange
            _timeProvider.Advance(MockSlskdClient.ConnectedFor + TimeSpan.FromSeconds(1));

            // Act
            var accepted = await _client.Connect();
            var connecting = await _client.GetServerState();
            _timeProvider.Advance(MockSlskdClient.ConnectingFor);
            var connected = await _client.GetServerState();

            // Assert
            Assert.That(accepted, Is.True);
            Assert.That(connecting.IsConnecting, Is.True);
            Assert.That(connected.IsConnected, Is.True);
        }

        [Test]
        public async Task GetServerState_ShouldGoRoundTheCycle()
        {
            // Arrange
            _timeProvider.Advance(MockSlskdClient.ConnectedFor + MockSlskdClient.DisconnectedFor + MockSlskdClient.ConnectingFor);

            // Act
            var state = await _client.GetServerState();

            // Assert
            Assert.That(state.IsConnected, Is.True);
        }
    }
}
