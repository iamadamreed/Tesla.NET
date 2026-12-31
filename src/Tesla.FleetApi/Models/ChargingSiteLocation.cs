using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Coordinates for a charging site.
/// </summary>
public sealed class ChargingSiteLocation
{
    /// <summary>Gets or sets latitude.</summary>
    [JsonPropertyName("lat")]
    public double? Latitude { get; set; }

    /// <summary>Gets or sets longitude.</summary>
    [JsonPropertyName("long")]
    public double? Longitude { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
