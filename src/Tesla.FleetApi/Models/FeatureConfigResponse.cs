using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Feature flags from <c>GET /api/1/users/feature_config</c>. Official Fleet API user docs do not list this path.
/// </summary>
public sealed class FeatureConfigResponse
{
    /// <summary>Gets or sets signaling flags.</summary>
    public FeatureConfigSignaling? Signaling { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
