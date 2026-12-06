using Microsoft.AspNetCore.DataProtection;
using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using System.Security.Cryptography;
using System.Text.Json;

namespace Rabbithole.Domain.Helpers.Auth
{
    public class CastLinkProtector(IDataProtectionProvider dataProtectionProvider) : ICastLinkProtector
    {
        private readonly ITimeLimitedDataProtector _protector = dataProtectionProvider.CreateProtector("Rabbithole.CastLink").ToTimeLimitedDataProtector();

        public string Protect(CastLink link, DateTimeOffset expiresAt) => _protector.Protect(JsonSerializer.Serialize(link), expiresAt);

        public CastLink? Unprotect(string token)
        {
            try
            {
                return JsonSerializer.Deserialize<CastLink>(_protector.Unprotect(token, out _));
            }
            catch (Exception ex) when (ex is CryptographicException or FormatException or JsonException)
            {
                return null;
            }
        }
    }
}
