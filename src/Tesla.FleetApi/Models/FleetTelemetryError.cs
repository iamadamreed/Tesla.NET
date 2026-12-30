using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// A fleet telemetry error reported after configuration.
/// </summary>
public sealed class FleetTelemetryError
{
    /// <summary>Gets or sets the error name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the error body.</summary>
    public string? Error { get; set; }

    /// <summary>Gets or sets the VIN.</summary>
    public string? Vin { get; set; }

    /// <summary>Gets or sets extra fields.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
