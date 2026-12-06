using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Auth;

namespace Rabbithole.Domain.Helpers.Auth
{
    public class UserCredentialsHelper(AppDbContext context, ICredentialProtector credentialProtector) : IUserCredentialsHelper
    {
        public async Task<NavidromeCredentials?> GetCredentials(int userId)
        {
            var user = await context.Users
                .Where(x => x.Id == userId)
                .Select(x => new { x.Username, x.EncryptedPassword })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                return null;
            }

            return new NavidromeCredentials
            {
                Username = user.Username,
                Password = credentialProtector.Unprotect(user.EncryptedPassword)
            };
        }
    }
}
