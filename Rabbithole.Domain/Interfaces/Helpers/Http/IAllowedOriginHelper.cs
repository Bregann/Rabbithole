namespace Rabbithole.Domain.Interfaces.Helpers.Http
{
    public interface IAllowedOriginHelper
    {
        /// <summary>True when a browser page at this origin may call the API with the user's cookies (the web app's own address)</summary>
        bool IsAllowedOrigin(string origin);

        /// <summary>Throws when the WebAppUrl setting is missing or not a URL, so a misconfigured API stops at startup</summary>
        void EnsureConfigured();
    }
}
