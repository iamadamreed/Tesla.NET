using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Response from <c>GET /api/1/vehicles/{vin}/fleet_telemetry_config</c>.
/// </summary>
public sealed class FleetTelemetryConfigGetResponse
{
    /// <summary>
    /// Gets or sets whether the vehicle has adopted the target config.
    /// </summary>
    /// <remarks>
    /// Live responses can report <see cref="Synced"/> as <see langword="true"/> while <see cref="Config"/> is <see langword="null"/>.
    /// </remarks>
    public bool? Synced { get; set; }

    /// <summary>Gets or sets whether the vehicle has reached the configuration limit.</summary>
    public bool? LimitReached { get; set; }

    /// <summary>Gets or sets whether the virtual key is paired.</summary>
    public bool? KeyPaired { get; set; }

    /// <summary>Gets or sets the current configuration. This can be <see langword="null"/> even when <see cref="Synced"/> is true.</summary>
    public JsonElement? Config { get; set; }

    /// <summary>Gets or sets extra fields.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
