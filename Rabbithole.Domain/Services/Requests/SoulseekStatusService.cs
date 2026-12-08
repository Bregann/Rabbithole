using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Api.Requests;
using Rabbithole.Domain.Interfaces.Helpers.Slskd;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Requests
{
    /// <summary>
    /// slskd sometimes drops its Soulseek connection, and Soulseek downloads then sit waiting. This reports the state and
    /// asks slskd to reconnect. An slskd that doesn't answer is a state to show here, not an error.
    /// </summary>
    public class SoulseekStatusService(ISlskdClient slskdClient) : ISoulseekStatusService
    {
        public async Task<GetSoulseekStatusDto> GetStatus()
        {
            if (!slskdClient.IsConfigured)
            {
                return new GetSoulseekStatusDto { State = SoulseekState.NotConfigured };
            }

            try
            {
                var server = await slskdClient.GetServerState();

                var state = server switch
                {
                    { IsConnected: true, IsLoggedIn: true } => SoulseekState.Connected,
                    { IsTransitioning: true } or { IsConnecting: true } or { IsLoggingIn: true } or { IsConnected: true } => SoulseekState.Connecting,
                    _ => SoulseekState.Disconnected
                };

                return new GetSoulseekStatusDto { State = state, Server = state == SoulseekState.Connected ? server.Address : null };
            }
            catch (ExternalServiceException ex)
            {
                Log.Warning($"[Soulseek] Couldn't read slskd's state: {ex.Message}");
                return new GetSoulseekStatusDto { State = SoulseekState.Unreachable };
            }
        }

        public async Task<Result> Reconnect()
        {
            if (!slskdClient.IsConfigured)
            {
                return Result.Fail("Soulseek isn't set up on this server");
            }

            if (!await slskdClient.Connect())
            {
                return Result.Fail("slskd's API key isn't allowed to reconnect it. Use slskd's primary key (SLSKD_API_KEY on the slskd container)");
            }

            Log.Information("[Soulseek] Asked slskd to reconnect");
            return Result.Ok();
        }
    }
}
