using Hangfire;
using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Settings.Requests;
using Rabbithole.Domain.DTOs.Settings.Responses;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Settings;
using Rabbithole.Domain.Interfaces.Api.WrapUp;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.ListenBrainz;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Settings
{
    public class AccountSettingsService(AppDbContext context, IListenBrainzClient listenBrainzClient, ICurrentUserHelper currentUserHelper, IBackgroundJobClient backgroundJobClient) : IAccountSettingsService
    {
        public async Task<GetAccountSettingsDto> GetAccountSettings()
        {
            var userId = currentUserHelper.UserId;

            return await context.Users
                .Where(x => x.Id == userId)
                .Select(x => new GetAccountSettingsDto { ListenBrainzUsername = x.ListenBrainzUsername, RadioSkipsLiveSongs = x.RadioSkipsLiveSongs })
                .FirstOrDefaultAsync()
                ?? throw new InvalidOperationException($"Signed-in user {userId} no longer exists");
        }

        public async Task<Result> UpdateListenBrainzUsername(UpdateListenBrainzUsernameRequest request)
        {
            var userId = currentUserHelper.UserId;
            var username = request.Username.TrimToNull();

            if (username != null && !await listenBrainzClient.UserExists(username))
            {
                return Result.NotFoundFail($"ListenBrainz has no user called {username}");
            }

            var updated = await context.Users
                .Where(x => x.Id == userId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.ListenBrainzUsername, username)
                    .SetProperty(x => x.ListenBrainzImportedAt, (DateTime?)null));

            if (updated == 0)
            {
                return Result.NotFoundFail("User not found");
            }

            // Copy the account's earlier listens in for the yearly wrap-up. Unlinking keeps the listens already copied
            if (username != null)
            {
                backgroundJobClient.Enqueue<IListenImportService>(x => x.ImportListens(userId));
            }

            Log.Information(username == null
                ? $"[Settings] User {userId} unlinked ListenBrainz"
                : $"[Settings] User {userId} linked ListenBrainz account {username}");

            return Result.Ok();
        }

        public async Task<Result> UpdateRadioSettings(UpdateRadioSettingsRequest request)
        {
            var userId = currentUserHelper.UserId;
            var updated = await context.Users
                .Where(x => x.Id == userId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RadioSkipsLiveSongs, request.SkipLiveSongs));

            if (updated == 0)
            {
                return Result.NotFoundFail("User not found");
            }

            Log.Information($"[Settings] User {userId} turned leaving out live songs on radio {(request.SkipLiveSongs ? "on" : "off")}");
            return Result.Ok();
        }
    }
}
