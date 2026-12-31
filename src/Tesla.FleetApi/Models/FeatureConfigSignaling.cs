using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Signaling flags from feature config. This endpoint is absent from the official user-endpoints page.
/// </summary>
public sealed class FeatureConfigSignaling
{
    /// <summary>Gets or sets whether signaling is enabled.</summary>
    public bool? Enabled { get; set; }

    /// <summary>Gets or sets whether connectivity subscription is enabled.</summary>
    public bool? SubscribeConnectivity { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
