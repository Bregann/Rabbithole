using Microsoft.AspNetCore.Http;
using Rabbithole.Domain.Interfaces.Helpers.Http;

namespace Rabbithole.Domain.Helpers.Http
{
    public class RequestUrlHelper(IHttpContextAccessor httpContextAccessor) : IRequestUrlHelper
    {
        // Only called while handling a request, so a missing context is a bug rather than a user error
        public string GetBaseUrl()
        {
            var request = httpContextAccessor.HttpContext?.Request
                ?? throw new InvalidOperationException("No request to take the API's address from");

            return $"{request.Scheme}://{request.Host}{request.PathBase}".TrimEnd('/');
        }
    }
}
