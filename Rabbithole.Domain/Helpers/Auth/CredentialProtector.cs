using Microsoft.AspNetCore.DataProtection;
using Rabbithole.Domain.Interfaces.Helpers.Auth;

namespace Rabbithole.Domain.Helpers.Auth
{
    public class CredentialProtector(IDataProtectionProvider dataProtectionProvider) : ICredentialProtector
    {
        private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector("Rabbithole.NavidromePassword");

        public string Protect(string password) => _protector.Protect(password);

        public string Unprotect(string encryptedPassword) => _protector.Unprotect(encryptedPassword);
    }
}
