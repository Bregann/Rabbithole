namespace Rabbithole.Domain.Interfaces.Helpers.Http
{
    public interface IRequestUrlHelper
    {
        /// <summary>
        /// The address the client reached the API on (scheme, host and path base, no trailing slash), e.g.
        /// https://rabbitholeapi.bregan.me. Behind the proxy the scheme comes from X-Forwarded-Proto
        /// </summary>
        string GetBaseUrl();
    }
}
