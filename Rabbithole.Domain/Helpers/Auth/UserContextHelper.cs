using Microsoft.AspNetCore.Http;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using System.Security.Claims;

namespace Rabbithole.Domain.Helpers.Auth
{
    public class UserContextHelper(IHttpContextAccessor httpContextAccessor) : IUserContextHelper
    {
        // Only called from [Authorize] endpoints, so a missing claim is a bug rather than a user error
        public int GetUserId()
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? throw new InvalidOperationException("No signed-in user on this request");

            return int.Parse(value);
        }

        public string GetUsername()
        {
            return httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.Name)?.Value
                ?? throw new InvalidOperationException("No signed-in user on this request");
        }
    }
}
