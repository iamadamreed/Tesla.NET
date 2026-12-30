using Tesla.Abstractions.Regions;

namespace Tesla.FleetApi;

/// <summary>
/// Configuration for <see cref="FleetApiClient"/>.
/// </summary>
public sealed class FleetApiOptions
{
    /// <summary>
    /// Gets or sets the Fleet API region.
    /// </summary>
    public TeslaRegion Region { get; set; } = TeslaRegion.NorthAmerica;

    /// <summary>
    /// Gets or sets an optional override for the Fleet API base URL. When unset, the regional URL is used.
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>
    /// Gets the resolved Fleet API base URL without a trailing slash.
    /// </summary>
    public string ResolvedBaseUrl =>
        string.IsNullOrWhiteSpace(BaseUrl)
            ? TeslaEndpoints.GetFleetApiBaseUrl(Region)
            : BaseUrl.Trim().TrimEnd('/');
}
