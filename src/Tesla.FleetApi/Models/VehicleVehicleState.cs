using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Vehicle-state block from vehicle data.
/// </summary>
public sealed class VehicleVehicleState
{
    /// <summary>Gets or sets the odometer.</summary>
    public double? Odometer { get; set; }

    /// <summary>Gets or sets the firmware version.</summary>
    public string? CarVersion { get; set; }

    /// <summary>Gets or sets whether the vehicle is locked.</summary>
    public bool? Locked { get; set; }

    /// <summary>Gets or sets whether Sentry Mode is on.</summary>
    public bool? SentryMode { get; set; }

    /// <summary>Gets or sets the block timestamp in milliseconds.</summary>
    public long? Timestamp { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
