using Rabbithole.Domain.DTOs.Remote;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Remote;

namespace Rabbithole.Tests.Helpers.Remote
{
    [TestFixture]
    public class RemoteDeviceRegistryTests
    {
        private RemoteDeviceRegistry _registry = null!;

        [SetUp]
        public void SetUp()
        {
            _registry = new RemoteDeviceRegistry();
        }

        private static ConnectedDevice Device(int userId, string connectionId, string deviceId, int minutesAgo = 0) => new()
        {
            UserId = userId,
            ConnectionId = connectionId,
            DeviceId = deviceId,
            Name = deviceId,
            Kind = RemoteDeviceKind.Web,
            ConnectedAt = DateTime.UtcNow.AddMinutes(-minutesAgo)
        };

        [Test]
        public void GetDevices_ShouldReturnOnlyThatUsersDevicesOldestFirst()
        {
            // Arrange
            _registry.Register(Device(1, "c-new", "phone", minutesAgo: 1));
            _registry.Register(Device(1, "c-old", "desktop", minutesAgo: 10));
            _registry.Register(Device(2, "c-other", "someone-else"));

            // Act
            var devices = _registry.GetDevices(1);

            // Assert
            Assert.That(devices.Select(x => x.DeviceId), Is.EqualTo(new[] { "desktop", "phone" }));
        }

        [Test]
        public void Register_WhenTheDeviceReconnects_ShouldReplaceItsOldConnection()
        {
            // Arrange
            _registry.Register(Device(1, "c-1", "phone"));

            // Act
            _registry.Register(Device(1, "c-2", "phone"));

            // Assert
            Assert.That(_registry.GetDevices(1), Has.Length.EqualTo(1));
            Assert.That(_registry.GetByConnection("c-1"), Is.Null);
            Assert.That(_registry.GetDevice(1, "phone")!.ConnectionId, Is.EqualTo("c-2"));
        }

        [Test]
        public void Register_WhenAnotherUserHasTheSameDeviceId_ShouldKeepBoth()
        {
            // Arrange
            _registry.Register(Device(1, "c-1", "shared-id"));

            // Act
            _registry.Register(Device(2, "c-2", "shared-id"));

            // Assert
            Assert.That(_registry.GetDevice(1, "shared-id")!.ConnectionId, Is.EqualTo("c-1"));
            Assert.That(_registry.GetDevice(2, "shared-id")!.ConnectionId, Is.EqualTo("c-2"));
        }

        [Test]
        public void Register_WhenTheUserHasTheMostDevices_ShouldRefuse()
        {
            // Arrange
            for (var i = 0; i < RemoteDeviceRegistry.MaxDevicesPerUser; i++)
            {
                _registry.Register(Device(1, $"c-{i}", $"device-{i}"));
            }

            // Act
            var registered = _registry.Register(Device(1, "c-extra", "one-too-many"));

            // Assert
            Assert.That(registered, Is.False);
            Assert.That(_registry.GetDevice(1, "one-too-many"), Is.Null);
        }

        [Test]
        public void Update_ShouldChangeTheStoredDevice_AndReadsShouldBeCopies()
        {
            // Arrange
            _registry.Register(Device(1, "c-1", "phone"));
            var before = _registry.GetByConnection("c-1")!;

            // Act
            var updated = _registry.Update("c-1", x => x.IsPlaying = true);
            before.Name = "changed by a caller";

            // Assert
            Assert.That(updated, Is.True);
            Assert.That(_registry.GetByConnection("c-1")!.IsPlaying, Is.True);
            Assert.That(_registry.GetByConnection("c-1")!.Name, Is.EqualTo("phone"));
        }

        [Test]
        public void Update_WhenTheConnectionIsUnknown_ShouldReturnFalse()
        {
            // Act
            var updated = _registry.Update("missing", x => x.IsPlaying = true);

            // Assert
            Assert.That(updated, Is.False);
        }

        [Test]
        public void Remove_ShouldReturnTheDeviceOnce()
        {
            // Arrange
            _registry.Register(Device(1, "c-1", "phone"));

            // Act
            var first = _registry.Remove("c-1");
            var second = _registry.Remove("c-1");

            // Assert
            Assert.That(first!.DeviceId, Is.EqualTo("phone"));
            Assert.That(second, Is.Null);
            Assert.That(_registry.GetDevices(1), Is.Empty);
        }
    }
}
