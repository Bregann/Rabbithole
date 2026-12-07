using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Settings.Requests;
using Rabbithole.Domain.DTOs.Settings.Responses;
using Rabbithole.Domain.Interfaces.Api.Settings;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.ListenBrainz;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Settings
{
    public class AccountSettingsService(AppDbContext context, IListenBrainzClient listenBrainzClient, ICurrentUserHelper currentUserHelper) : IAccountSettingsService
    {
        public async Task<GetAccountSettingsDto> GetAccountSettings()
        {
            var userId = currentUserHelper.UserId;

            return await context.Users
                .Where(x => x.Id == userId)
                .Select(x => new GetAccountSettingsDto { ListenBrainzUsername = x.ListenBrainzUsername })
                .FirstOrDefaultAsync()
                ?? throw new InvalidOperationException($"Signed-in user {userId} no longer exists");
        }

        public async Task<Result> UpdateListenBrainzUsername(UpdateListenBrainzUsernameRequest request)
        {
            var userId = currentUserHelper.UserId;
            var username = string.IsNullOrWhiteSpace(request.Username) ? null : request.Username.Trim();

            if (username != null && !await listenBrainzClient.UserExists(username))
            {
                return Result.NotFoundFail($"ListenBrainz has no user called {username}");
            }

            var updated = await context.Users
                .Where(x => x.Id == userId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.ListenBrainzUsername, username));

            if (updated == 0)
            {
                return Result.NotFoundFail("User not found");
            }

            Log.Information(username == null
                ? $"[Settings] User {userId} unlinked ListenBrainz"
                : $"[Settings] User {userId} linked ListenBrainz account {username}");

            return Result.Ok();
        }
    }
}
