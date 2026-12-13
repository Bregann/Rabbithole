using Rabbithole.Domain.DTOs.Remote;
using Rabbithole.Domain.DTOs.Remote.Requests;
using Rabbithole.Domain.DTOs.Remote.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Api.Remote;
using Rabbithole.Domain.Interfaces.Helpers.Remote;
using Rabbithole.Domain.Results;
using Serilog;
using System.Text.RegularExpressions;

namespace Rabbithole.Domain.Services.Remote
{
    public partial class RemoteControlService(IRemoteDeviceRegistry registry, IRemoteClientNotifier notifier, TimeProvider timeProvider) : IRemoteControlService
    {
        private const int MaxNameLength = 60;
        private const string NotRegistered = "Register this device first";

        public async Task<Result<GetRemoteDevicesDto>> RegisterDevice(int userId, string connectionId, RegisterDeviceRequest request)
        {
            if (!DeviceIdPattern().IsMatch(request.DeviceId ?? ""))
            {
                return Result.Fail<GetRemoteDevicesDto>("That device id isn't valid");
            }

            if (!Enum.IsDefined(request.Kind))
            {
                return Result.Fail<GetRemoteDevicesDto>("That kind of device isn't known");
            }

            var name = (request.Name ?? "").Trim();
            name = name.Length == 0 ? "Unknown device" : name[..Math.Min(name.Length, MaxNameLength)];

            var registered = registry.Register(new ConnectedDevice
            {
                UserId = userId,
                ConnectionId = connectionId,
                DeviceId = request.DeviceId!,
                Name = name,
                Kind = request.Kind,
                ConnectedAt = timeProvider.GetUtcNow().UtcDateTime
            });

            if (!registered)
            {
                return Result.Fail<GetRemoteDevicesDto>("Too many devices are connected. Close Rabbithole on one of them and try again");
            }

            Log.Information($"[Remote] {name} ({request.Kind}) connected for user {userId}");

            var devices = Devices(userId);
            await notifier.SendDevices(userId, devices);
            return Result.Ok(devices);
        }

        public async Task<Result> UpdateDeviceState(string connectionId, UpdateDeviceStateRequest request)
        {
            if (!IsPosition(request.PositionSeconds))
            {
                return Result.Fail("That isn't a valid position");
            }

            if (!IsVolume(request.Volume))
            {
                return Result.Fail("Volume must be between 0 and 1");
            }

            var device = registry.GetByConnection(connectionId);

            var updated = device != null && registry.Update(connectionId, x =>
            {
                x.CurrentSong = request.CurrentSong;
                x.IsPlaying = request.IsPlaying && request.CurrentSong != null;
                x.PositionSeconds = request.PositionSeconds;
                x.Volume = request.Volume;
            });

            if (!updated)
            {
                return Result.NotFoundFail(NotRegistered);
            }

            await notifier.SendDevices(device!.UserId, Devices(device.UserId));
            return Result.Ok();
        }

        public async Task<Result> SendCommand(string connectionId, SendRemoteCommandRequest request)
        {
            var sender = registry.GetByConnection(connectionId);

            if (sender == null)
            {
                return Result.NotFoundFail(NotRegistered);
            }

            // Only ever another device of the same user: a device id from someone else's account is simply not found
            var target = registry.GetDevice(sender.UserId, request.TargetDeviceId ?? "");

            if (target == null)
            {
                return Result.NotFoundFail("That device isn't connected any more");
            }

            var invalid = Validate(sender.UserId, target, request);

            if (invalid != null)
            {
                return invalid;
            }

            await notifier.SendCommand(target.ConnectionId, new RemoteCommandDto
            {
                Type = request.Type,
                FromDeviceId = sender.DeviceId,
                PositionSeconds = request.Type == RemoteCommandType.Seek ? request.PositionSeconds : null,
                Volume = request.Type == RemoteCommandType.SetVolume ? request.Volume : null,
                ToDeviceId = request.Type == RemoteCommandType.TransferOut ? request.ToDeviceId : null
            });

            Log.Information($"[Remote] {sender.Name} sent {request.Type} to {target.Name}");
            return Result.Ok();
        }

        public async Task DisconnectDevice(string connectionId)
        {
            var device = registry.Remove(connectionId);

            if (device == null)
            {
                return;
            }

            Log.Information($"[Remote] {device.Name} disconnected for user {device.UserId}");
            await notifier.SendDevices(device.UserId, Devices(device.UserId));
        }

        /// <summary>The failure for a command that's missing what its type needs, or null when it's fine</summary>
        private Result? Validate(int userId, ConnectedDevice target, SendRemoteCommandRequest request)
        {
            return request.Type switch
            {
                RemoteCommandType.Seek when request.PositionSeconds is not { } position || !IsPosition(position) =>
                    Result.Fail("Seek needs a valid position"),
                RemoteCommandType.SetVolume when request.Volume is not { } volume || !IsVolume(volume) =>
                    Result.Fail("Volume must be between 0 and 1"),
                RemoteCommandType.TransferOut when string.IsNullOrEmpty(request.ToDeviceId) || request.ToDeviceId == target.DeviceId =>
                    Result.Fail("Choose another device to play on"),
                RemoteCommandType.TransferOut when registry.GetDevice(userId, request.ToDeviceId!) == null =>
                    Result.NotFoundFail("That device isn't connected any more"),
                _ when !Enum.IsDefined(request.Type) => Result.Fail("That command isn't known"),
                _ => null
            };
        }

        private GetRemoteDevicesDto Devices(int userId) => new()
        {
            Devices = registry.GetDevices(userId)
                .Select(x => new RemoteDeviceItem
                {
                    DeviceId = x.DeviceId,
                    Name = x.Name,
                    Kind = x.Kind,
                    CurrentSong = x.CurrentSong,
                    IsPlaying = x.IsPlaying,
                    PositionSeconds = x.PositionSeconds,
                    Volume = x.Volume
                })
                .ToArray()
        };

        private static bool IsPosition(double seconds) => double.IsFinite(seconds) && seconds >= 0;

        private static bool IsVolume(double volume) => double.IsFinite(volume) && volume is >= 0 and <= 1;

        /// <summary>The apps make a UUID; allow any short id of safe characters</summary>
        [GeneratedRegex("^[A-Za-z0-9_-]{8,64}$")]
        private static partial Regex DeviceIdPattern();
    }
}
