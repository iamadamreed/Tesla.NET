namespace Tesla.Abstractions.Regions;

/// <summary>
/// Official Tesla Fleet API and OAuth base URLs.
/// </summary>
/// <remarks>
/// Values are taken from Tesla's Fleet API documentation:
/// https://developer.tesla.com/docs/fleet-api/getting-started/regions-countries
/// and https://developer.tesla.com/docs/fleet-api/authentication/third-party-tokens.
/// </remarks>
public static class TeslaEndpoints
{
    /// <summary>
    /// North America and Asia-Pacific (excluding China) Fleet API base URL.
    /// </summary>
    public const string NorthAmericaBaseUrl = "https://fleet-api.prd.na.vn.cloud.tesla.com";

    /// <summary>
    /// Europe, Middle East, and Africa Fleet API base URL.
    /// </summary>
    public const string EuropeBaseUrl = "https://fleet-api.prd.eu.vn.cloud.tesla.com";

    /// <summary>
    /// China Fleet API base URL.
    /// </summary>
    public const string ChinaBaseUrl = "https://fleet-api.prd.cn.vn.cloud.tesla.cn";

    /// <summary>
    /// Browser authorization endpoint for the authorization-code flow.
    /// </summary>
    public const string AuthorizationEndpoint = "https://auth.tesla.com/oauth2/v3/authorize";

    /// <summary>
    /// Token endpoint used by application servers. Tesla requires this host for token exchange and refresh.
    /// </summary>
    public const string TokenEndpoint = "https://fleet-auth.prd.vn.cloud.tesla.com/oauth2/v3/token";

    /// <summary>
    /// Returns the Fleet API base URL for <paramref name="region"/>.
    /// </summary>
    /// <param name="region">The operating region.</param>
    /// <returns>The regional Fleet API origin without a trailing slash.</returns>
    public static string GetFleetApiBaseUrl(TeslaRegion region) => region switch
    {
        TeslaRegion.NorthAmerica => NorthAmericaBaseUrl,
        TeslaRegion.Europe => EuropeBaseUrl,
        TeslaRegion.China => ChinaBaseUrl,
        _ => throw new ArgumentOutOfRangeException(nameof(region), region, "Unknown Tesla region."),
    };

    /// <summary>
    /// Maps a Fleet API base URL returned by <c>GET /api/1/users/region</c> onto a <see cref="TeslaRegion"/>.
    /// </summary>
    /// <param name="baseUrl">The regional Fleet API base URL.</param>
    /// <returns>The matching region.</returns>
    /// <exception cref="ArgumentException">Thrown when the URL is not a known Tesla Fleet API origin.</exception>
    public static TeslaRegion ParseRegionFromBaseUrl(string baseUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        string normalized = baseUrl.Trim().TrimEnd('/');
        if (normalized.Equals(NorthAmericaBaseUrl, StringComparison.OrdinalIgnoreCase))
        {
            return TeslaRegion.NorthAmerica;
        }

        if (normalized.Equals(EuropeBaseUrl, StringComparison.OrdinalIgnoreCase))
        {
            return TeslaRegion.Europe;
        }

        if (normalized.Equals(ChinaBaseUrl, StringComparison.OrdinalIgnoreCase))
        {
            return TeslaRegion.China;
        }

        throw new ArgumentException($"Unrecognized Tesla Fleet API base URL '{baseUrl}'.", nameof(baseUrl));
    }
}
