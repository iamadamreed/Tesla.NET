using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Drive-state block from live vehicle data. Cached vehicle data never includes this block.
/// </summary>
public sealed class VehicleDriveState
{
    /// <summary>Gets or sets latitude when location is available.</summary>
    public double? Latitude { get; set; }

    /// <summary>Gets or sets longitude when location is available.</summary>
    public double? Longitude { get; set; }

    /// <summary>Gets or sets heading.</summary>
    public int? Heading { get; set; }

    /// <summary>Gets or sets the shift state.</summary>
    public string? ShiftState { get; set; }

    /// <summary>Gets or sets speed.</summary>
    public double? Speed { get; set; }

    /// <summary>Gets or sets the block timestamp in milliseconds.</summary>
    public long? Timestamp { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
