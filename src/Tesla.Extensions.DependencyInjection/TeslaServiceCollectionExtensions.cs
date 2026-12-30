using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Tesla.Abstractions.Auth;
using Tesla.Auth;
using Tesla.FleetApi;

namespace Tesla.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for registering core Tesla.NET services with an <see cref="IServiceCollection"/>.
/// </summary>
public static class TeslaServiceCollectionExtensions
{
    /// <summary>
    /// Registers Tesla.NET auth, token storage, and the Fleet API client.
    /// </summary>
    /// <remarks>
    /// Every default registration uses <c>TryAddSingleton</c>, so pre-registered services take precedence.
    /// Telemetry config building and JWS signing live in <c>Tesla.Telemetry</c> and are not registered here.
    /// </remarks>
    /// <param name="services">The target service collection.</param>
    /// <param name="configure">Optional callback to configure <see cref="TeslaOptions"/>.</param>
    /// <returns>The updated service collection.</returns>
    public static IServiceCollection AddTesla(
        this IServiceCollection services,
        Action<TeslaOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        TeslaOptions options = new();
        configure?.Invoke(options);

        services.TryAddSingleton(options);
        services.TryAddSingleton(options.Auth);
        services.TryAddSingleton(options.FleetApi);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ITokenStore, InMemoryTokenStore>();

        services.AddHttpClient("Tesla.Auth");
        services.AddHttpClient("Tesla.FleetApi");

        services.TryAddSingleton<ITeslaAuthClient>(static sp =>
            new TeslaAuthClient(
                sp.GetRequiredService<IHttpClientFactory>().CreateClient("Tesla.Auth"),
                sp.GetRequiredService<TeslaAuthOptions>(),
                sp.GetRequiredService<TimeProvider>(),
                sp.GetService<ILogger<TeslaAuthClient>>()));

        services.TryAddSingleton<IAccessTokenProvider>(static sp =>
            new StoredAccessTokenProvider(
                sp.GetRequiredService<ITeslaAuthClient>(),
                sp.GetRequiredService<ITokenStore>(),
                sp.GetRequiredService<TeslaAuthOptions>(),
                sp.GetRequiredService<TimeProvider>()));

        services.TryAddSingleton<IFleetApiClient>(static sp =>
            new FleetApiClient(
                sp.GetRequiredService<IHttpClientFactory>().CreateClient("Tesla.FleetApi"),
                sp.GetRequiredService<IAccessTokenProvider>(),
                sp.GetRequiredService<FleetApiOptions>(),
                sp.GetService<ILogger<FleetApiClient>>()));

        return services;
    }
}
