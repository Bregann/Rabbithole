using Moq;
using Rabbithole.Domain.DTOs.Remote.Requests;
using Rabbithole.Domain.DTOs.Remote.Responses;
using Rabbithole.Domain.DTOs.Shared;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Remote;
using Rabbithole.Domain.Interfaces.Helpers.Remote;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Remote;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Remote
{
    [TestFixture]
    public class RemoteControlServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private const int UserId = 1;
        private const int OtherUserId = 2;
        private const string PhoneId = "phone-0001";
        private const string DesktopId = "desktop-0001";

        private RemoteDeviceRegistry _registry = null!;
        private Mock<IRemoteClientNotifier> _notifier = null!;
        private RemoteControlService _remoteControlService = null!;

        private static readonly SongItem _song = new()
        {
            Id = "song-1",
            Title = "Harbour Lights",
            ArtistName = "The Lowlands",
            AlbumName = "Paper Moons",
            DurationSeconds = 201,
            IsFavourite = false,
            PlayCount = 3
        };

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _registry = new RemoteDeviceRegistry();
            _notifier = MockFactory.CreateRemoteClientNotifier();
            _remoteControlService = new RemoteControlService(_registry, _notifier.Object, TimeProvider.System);
        }

        private Task<Result<GetRemoteDevicesDto>> Register(string connectionId, string deviceId, int userId = UserId, string name = "Device") =>
            _remoteControlService.RegisterDevice(userId, connectionId, new RegisterDeviceRequest { DeviceId = deviceId, Name = name, Kind = RemoteDeviceKind.Android });

        private async Task RegisterPhoneAndDesktop()
        {
            await Register("c-phone", PhoneId, name: "Phone");
            await Register("c-desktop", DesktopId, name: "Desktop");
            _notifier.Invocations.Clear();
        }

        [Test]
        public async Task RegisterDevice_ShouldReturnTheUsersDevices_AndTellThem()
        {
            // Arrange
            await Register("c-phone", PhoneId, name: "Phone");
            await Register("c-someone", "someone-0001", userId: OtherUserId);

            // Act
            var result = await Register("c-desktop", DesktopId, name: "  Desktop  ");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Devices.Select(x => x.Name), Is.EqualTo(new[] { "Phone", "Desktop" }));
            _notifier.Verify(x => x.SendDevices(UserId, It.Is<GetRemoteDevicesDto>(d => d.Devices.Length == 2)), Times.Once);
        }

        [Test]
        public async Task RegisterDevice_WhenNameIsBlankOrLong_ShouldTidyIt()
        {
            // Act
            var blank = await Register("c-1", "device-blank", name: "   ");
            var longName = await Register("c-2", "device-long", name: new string('x', 100));

            // Assert
            Assert.That(blank.Value.Devices[0].Name, Is.EqualTo("Unknown device"));
            Assert.That(longName.Value.Devices[1].Name, Has.Length.EqualTo(60));
        }

        [TestCase("")]
        [TestCase("short")]
        [TestCase("has spaces in it")]
        [TestCase("../../etc/passwd")]
        public async Task RegisterDevice_WhenDeviceIdIsInvalid_ShouldFail(string deviceId)
        {
            // Act
            var result = await Register("c-1", deviceId);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("That device id isn't valid"));
            _notifier.Verify(x => x.SendDevices(It.IsAny<int>(), It.IsAny<GetRemoteDevicesDto>()), Times.Never);
        }

        [Test]
        public async Task RegisterDevice_WhenKindIsUnknown_ShouldFail()
        {
            // Act
            var result = await _remoteControlService.RegisterDevice(UserId, "c-1", new RegisterDeviceRequest { DeviceId = PhoneId, Name = "Phone", Kind = (RemoteDeviceKind)99 });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("That kind of device isn't known"));
        }

        [Test]
        public async Task RegisterDevice_WhenTooManyDevicesAreConnected_ShouldFail()
        {
            // Arrange
            for (var i = 0; i < RemoteDeviceRegistry.MaxDevicesPerUser; i++)
            {
                await Register($"c-{i}", $"device-{i:0000}");
            }

            // Act
            var result = await Register("c-extra", "device-extra");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Too many devices are connected. Close Rabbithole on one of them and try again"));
        }

        [Test]
        public async Task UpdateDeviceState_ShouldStoreIt_AndTellTheUsersDevices()
        {
            // Arrange
            await RegisterPhoneAndDesktop();

            // Act
            var result = await _remoteControlService.UpdateDeviceState("c-phone", new UpdateDeviceStateRequest { CurrentSong = _song, IsPlaying = true, PositionSeconds = 42.5, Volume = 0.8 });

            // Assert
            Assert.That(result.Success, Is.True);
            var phone = _registry.GetDevice(UserId, PhoneId)!;
            Assert.That(phone.CurrentSong!.Id, Is.EqualTo("song-1"));
            Assert.That(phone.IsPlaying, Is.True);
            Assert.That(phone.PositionSeconds, Is.EqualTo(42.5));
            Assert.That(phone.Volume, Is.EqualTo(0.8));
            _notifier.Verify(x => x.SendDevices(UserId, It.Is<GetRemoteDevicesDto>(d => d.Devices.Single(y => y.DeviceId == PhoneId).IsPlaying)), Times.Once);
        }

        [Test]
        public async Task UpdateDeviceState_WhenNothingIsLoaded_ShouldNotReportPlaying()
        {
            // Arrange
            await RegisterPhoneAndDesktop();

            // Act
            await _remoteControlService.UpdateDeviceState("c-phone", new UpdateDeviceStateRequest { CurrentSong = null, IsPlaying = true, PositionSeconds = 0, Volume = 1 });

            // Assert
            Assert.That(_registry.GetDevice(UserId, PhoneId)!.IsPlaying, Is.False);
        }

        [Test]
        public async Task UpdateDeviceState_WhenNotRegistered_ShouldReturnNotFound()
        {
            // Act
            var result = await _remoteControlService.UpdateDeviceState("c-unknown", new UpdateDeviceStateRequest { IsPlaying = false, PositionSeconds = 0, Volume = 1 });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Register this device first"));
        }

        [TestCase(-1, 0.5, "That isn't a valid position")]
        [TestCase(double.NaN, 0.5, "That isn't a valid position")]
        [TestCase(10, 1.5, "Volume must be between 0 and 1")]
        [TestCase(10, -0.1, "Volume must be between 0 and 1")]
        public async Task UpdateDeviceState_WhenValuesAreOutOfRange_ShouldFail(double position, double volume, string error)
        {
            // Arrange
            await RegisterPhoneAndDesktop();

            // Act
            var result = await _remoteControlService.UpdateDeviceState("c-phone", new UpdateDeviceStateRequest { IsPlaying = false, PositionSeconds = position, Volume = volume });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo(error));
        }

        [Test]
        public async Task SendCommand_ShouldForwardItToTheTargetsConnection()
        {
            // Arrange
            await RegisterPhoneAndDesktop();

            // Act
            var result = await _remoteControlService.SendCommand("c-phone", new SendRemoteCommandRequest { TargetDeviceId = DesktopId, Type = RemoteCommandType.Seek, PositionSeconds = 61, Volume = 0.2 });

            // Assert
            Assert.That(result.Success, Is.True);
            _notifier.Verify(x => x.SendCommand("c-desktop", It.Is<RemoteCommandDto>(c =>
                c.Type == RemoteCommandType.Seek && c.FromDeviceId == PhoneId && c.PositionSeconds == 61 && c.Volume == null && c.ToDeviceId == null)), Times.Once);
        }

        [Test]
        public async Task SendCommand_TransferOut_ShouldNameTheDeviceToCarryOn()
        {
            // Arrange
            await RegisterPhoneAndDesktop();

            // Act
            var result = await _remoteControlService.SendCommand("c-phone", new SendRemoteCommandRequest { TargetDeviceId = DesktopId, Type = RemoteCommandType.TransferOut, ToDeviceId = PhoneId });

            // Assert
            Assert.That(result.Success, Is.True);
            _notifier.Verify(x => x.SendCommand("c-desktop", It.Is<RemoteCommandDto>(c => c.Type == RemoteCommandType.TransferOut && c.ToDeviceId == PhoneId)), Times.Once);
        }

        [Test]
        public async Task SendCommand_WhenSenderIsNotRegistered_ShouldReturnNotFound()
        {
            // Arrange
            await RegisterPhoneAndDesktop();

            // Act
            var result = await _remoteControlService.SendCommand("c-unknown", new SendRemoteCommandRequest { TargetDeviceId = DesktopId, Type = RemoteCommandType.Pause });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Register this device first"));
        }

        [Test]
        public async Task SendCommand_WhenTargetIsAnotherUsersDevice_ShouldReturnNotFound()
        {
            // Arrange
            await RegisterPhoneAndDesktop();
            await Register("c-someone", "someone-0001", userId: OtherUserId);

            // Act
            var result = await _remoteControlService.SendCommand("c-phone", new SendRemoteCommandRequest { TargetDeviceId = "someone-0001", Type = RemoteCommandType.Pause });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("That device isn't connected any more"));
            _notifier.Verify(x => x.SendCommand(It.IsAny<string>(), It.IsAny<RemoteCommandDto>()), Times.Never);
        }

        [TestCase(RemoteCommandType.Seek, null, null, null, "Seek needs a valid position")]
        [TestCase(RemoteCommandType.Seek, -5.0, null, null, "Seek needs a valid position")]
        [TestCase(RemoteCommandType.SetVolume, null, null, null, "Volume must be between 0 and 1")]
        [TestCase(RemoteCommandType.SetVolume, null, 2.0, null, "Volume must be between 0 and 1")]
        [TestCase(RemoteCommandType.TransferOut, null, null, null, "Choose another device to play on")]
        [TestCase(RemoteCommandType.TransferOut, null, null, DesktopId, "Choose another device to play on")]
        [TestCase((RemoteCommandType)99, null, null, null, "That command isn't known")]
        public async Task SendCommand_WhenItIsMissingWhatItNeeds_ShouldFail(RemoteCommandType type, double? position, double? volume, string? toDeviceId, string error)
        {
            // Arrange
            await RegisterPhoneAndDesktop();

            // Act
            var result = await _remoteControlService.SendCommand("c-phone", new SendRemoteCommandRequest { TargetDeviceId = DesktopId, Type = type, PositionSeconds = position, Volume = volume, ToDeviceId = toDeviceId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo(error));
        }

        [Test]
        public async Task SendCommand_WhenTransferringToADeviceThatIsGone_ShouldReturnNotFound()
        {
            // Arrange
            await RegisterPhoneAndDesktop();

            // Act
            var result = await _remoteControlService.SendCommand("c-phone", new SendRemoteCommandRequest { TargetDeviceId = DesktopId, Type = RemoteCommandType.TransferOut, ToDeviceId = "gone-000001" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("That device isn't connected any more"));
        }

        [Test]
        public async Task DisconnectDevice_ShouldForgetIt_AndTellTheOthers()
        {
            // Arrange
            await RegisterPhoneAndDesktop();

            // Act
            await _remoteControlService.DisconnectDevice("c-phone");

            // Assert
            Assert.That(_registry.GetDevice(UserId, PhoneId), Is.Null);
            _notifier.Verify(x => x.SendDevices(UserId, It.Is<GetRemoteDevicesDto>(d => d.Devices.Length == 1 && d.Devices[0].DeviceId == DesktopId)), Times.Once);
        }

        [Test]
        public async Task DisconnectDevice_WhenItNeverRegistered_ShouldTellNobody()
        {
            // Act
            await _remoteControlService.DisconnectDevice("c-unknown");

            // Assert
            _notifier.Verify(x => x.SendDevices(It.IsAny<int>(), It.IsAny<GetRemoteDevicesDto>()), Times.Never);
        }
    }
}
