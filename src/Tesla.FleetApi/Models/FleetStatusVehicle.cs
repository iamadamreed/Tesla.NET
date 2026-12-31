using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Per-VIN fleet status fields documented by Tesla.
/// </summary>
public sealed class FleetStatusVehicle
{
    /// <summary>Gets or sets whether Vehicle Command Protocol is required.</summary>
    public bool? VehicleCommandProtocolRequired { get; set; }

    /// <summary>Gets or sets the Safety-screen streaming toggle.</summary>
    public bool? SafetyScreenStreamingToggleEnabled { get; set; }

    /// <summary>Gets or sets firmware version.</summary>
    public string? FirmwareVersion { get; set; }

    /// <summary>Gets or sets fleet telemetry client version.</summary>
    public string? FleetTelemetryVersion { get; set; }

    /// <summary>Gets or sets the number of keys on the vehicle.</summary>
    public int? TotalNumberOfKeys { get; set; }

    /// <summary>Gets or sets whether the vehicle qualifies for discounted vehicle_data calls.</summary>
    public bool? DiscountedDeviceData { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
