using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Vehicle option details. Official docs omit the response schema.
/// </summary>
public sealed class VehicleOptionsResponse
{
    /// <summary>Gets or sets the VIN.</summary>
    public string? Vin { get; set; }

    /// <summary>Gets or sets option codes when Tesla returns a list.</summary>
    public IReadOnlyList<VehicleOption>? Codes { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
