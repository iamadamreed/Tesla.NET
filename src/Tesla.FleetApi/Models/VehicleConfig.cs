using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Vehicle configuration block from live vehicle data.
/// </summary>
public sealed class VehicleConfig
{
    /// <summary>Gets or sets the car type.</summary>
    public string? CarType { get; set; }

    /// <summary>Gets or sets the exterior color.</summary>
    public string? ExteriorColor { get; set; }

    /// <summary>Gets or sets the wheel type.</summary>
    public string? WheelType { get; set; }

    /// <summary>Gets or sets the block timestamp in milliseconds.</summary>
    public long? Timestamp { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
