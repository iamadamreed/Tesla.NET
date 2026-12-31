using Tesla.FleetApi.Models;

namespace Tesla.FleetApi;

/// <inheritdoc cref="FleetApiClient"/>
public sealed partial class FleetApiClient
{
    /// <inheritdoc />
    public Task<UserMeResponse> GetUserMeAsync(CancellationToken cancellationToken = default) =>
        GetResponseAsync("/api/1/users/me", FleetApiJsonContext.Default.FleetApiEnvelopeUserMeResponse, cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<UserOrder>> GetUserOrdersAsync(CancellationToken cancellationToken = default) =>
        GetListAsync("/api/1/users/orders", FleetApiJsonContext.Default.FleetApiEnvelopeListUserOrder, cancellationToken);

    /// <inheritdoc />
    public Task<UserRegionResponse> GetUserRegionAsync(CancellationToken cancellationToken = default) =>
        GetResponseAsync("/api/1/users/region", FleetApiJsonContext.Default.FleetApiEnvelopeUserRegionResponse, cancellationToken);

    /// <inheritdoc />
    public Task<FeatureConfigResponse> GetUserFeatureConfigAsync(CancellationToken cancellationToken = default) =>
        GetResponseAsync("/api/1/users/feature_config", FleetApiJsonContext.Default.FleetApiEnvelopeFeatureConfigResponse, cancellationToken);
}
