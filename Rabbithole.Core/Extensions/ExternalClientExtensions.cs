using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Settings;

namespace Rabbithole.Core.Extensions
{
    /// <summary>
    /// Maps an external client's interface to its typed HttpClient (registered with AddHttpClient&lt;TImplementation&gt;),
    /// so each client's timeout and headers are set up once and both builds resolve it the same way.
    /// </summary>
    public static class ExternalClientExtensions
    {
        public static IServiceCollection AddExternalClient<TClient, TImplementation>(this IServiceCollection services)
            where TClient : class
            where TImplementation : class, TClient
        {
            return services.AddScoped<TClient>(sp => sp.GetRequiredService<TImplementation>());
        }

#if DEBUG
        /// <summary>
        /// Like <see cref="AddExternalClient{TClient, TImplementation}"/>, but with no NavidromeUrl setting it hands out
        /// the mock instead, so the whole app runs against the made-up library. Settings load after the container is built,
        /// so the choice is made each time the client is resolved.
        /// </summary>
        public static IServiceCollection AddExternalClientOrMock<TClient, TImplementation, TMock>(this IServiceCollection services)
            where TClient : class
            where TImplementation : class, TClient
            where TMock : class, TClient
        {
            services.AddSingleton<TMock>();
            return services.AddScoped<TClient>(sp =>
                string.IsNullOrWhiteSpace(sp.GetRequiredService<IEnvironmentalSettingHelper>().GetEnvironmentalSettingValue(EnvironmentalSettingEnum.NavidromeUrl))
                    ? sp.GetRequiredService<TMock>()
                    : sp.GetRequiredService<TImplementation>());
        }
#endif
    }
}
