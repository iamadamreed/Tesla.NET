using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// GUI settings block from vehicle data.
/// </summary>
public sealed class VehicleGuiSettings
{
    /// <summary>Gets or sets distance units.</summary>
    public string? GuiDistanceUnits { get; set; }

    /// <summary>Gets or sets temperature units.</summary>
    public string? GuiTemperatureUnits { get; set; }

    /// <summary>Gets or sets charge-rate units.</summary>
    public string? GuiChargeRateUnits { get; set; }

    /// <summary>Gets or sets the block timestamp in milliseconds.</summary>
    public long? Timestamp { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
