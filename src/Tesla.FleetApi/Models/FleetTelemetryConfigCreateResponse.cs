using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Result of creating a fleet telemetry configuration.
/// </summary>
public sealed class FleetTelemetryConfigCreateResponse
{
    /// <summary>Gets or sets whether the configuration was updated.</summary>
    public bool? UpdatedVehicles { get; set; }

    /// <summary>Gets or sets skipped VINs and reasons.</summary>
    public FleetTelemetrySkippedVehicles? SkippedVehicles { get; set; }

    /// <summary>Gets or sets extra fields.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
