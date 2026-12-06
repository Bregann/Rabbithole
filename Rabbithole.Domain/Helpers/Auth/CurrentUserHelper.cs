using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Auth;

namespace Rabbithole.Domain.Helpers.Auth
{
    public class CurrentUserHelper(IUserContextHelper userContextHelper, IUserCredentialsHelper userCredentialsHelper) : ICurrentUserHelper
    {
        private NavidromeCredentials? _credentials;

        public int UserId => userContextHelper.GetUserId();

        public async Task<NavidromeCredentials> GetCredentials()
        {
            _credentials ??= await userCredentialsHelper.GetCredentials(UserId)
                ?? throw new InvalidOperationException($"Signed-in user {UserId} no longer exists");

            return _credentials;
        }
    }
}
