using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Auth;

namespace Rabbithole.Domain.Helpers.Auth
{
    public class CurrentUserHelper(AppDbContext context, IUserContextHelper userContextHelper, ICredentialProtector credentialProtector) : ICurrentUserHelper
    {
        private NavidromeCredentials? _credentials;

        public int UserId => userContextHelper.GetUserId();

        public async Task<NavidromeCredentials> GetCredentials()
        {
            if (_credentials != null)
            {
                return _credentials;
            }

            var user = await context.Users
                .Where(x => x.Id == UserId)
                .Select(x => new { x.Username, x.EncryptedPassword })
                .FirstOrDefaultAsync()
                ?? throw new InvalidOperationException($"Signed-in user {UserId} no longer exists");

            _credentials = new NavidromeCredentials
            {
                Username = user.Username,
                Password = credentialProtector.Unprotect(user.EncryptedPassword)
            };

            return _credentials;
        }
    }
}
