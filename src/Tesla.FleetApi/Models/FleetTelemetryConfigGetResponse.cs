using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Response from <c>GET /api/1/vehicles/{vin}/fleet_telemetry_config</c>.
/// </summary>
public sealed class FleetTelemetryConfigGetResponse
{
    /// <summary>Gets or sets whether the vehicle has adopted the target config.</summary>
    public bool? Synced { get; set; }

    /// <summary>Gets or sets whether the vehicle has reached the configuration limit.</summary>
    public bool? LimitReached { get; set; }

    /// <summary>Gets or sets the current configuration.</summary>
    public JsonElement? Config { get; set; }

    /// <summary>Gets or sets extra fields.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
