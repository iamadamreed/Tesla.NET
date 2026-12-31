using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Climate-state block from vehicle data.
/// </summary>
public sealed class VehicleClimateState
{
    /// <summary>Gets or sets the cabin temperature.</summary>
    public double? InsideTemp { get; set; }

    /// <summary>Gets or sets the outside temperature.</summary>
    public double? OutsideTemp { get; set; }

    /// <summary>Gets or sets whether climate is on.</summary>
    public bool? IsClimateOn { get; set; }

    /// <summary>Gets or sets the block timestamp in milliseconds.</summary>
    public long? Timestamp { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
