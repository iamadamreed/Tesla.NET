using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Vehicle specifications recorded at sale, plus optional battery health estimates.
/// </summary>
public sealed class VehicleSpecsResponse
{
    /// <summary>Gets or sets the VIN.</summary>
    public string? Vin { get; set; }

    /// <summary>Gets or sets the model.</summary>
    public string? Model { get; set; }

    /// <summary>Gets or sets current estimated usable pack energy in kWh.</summary>
    [JsonPropertyName("batteryCapacityKwh")]
    public double? BatteryCapacityKwh { get; set; }

    /// <summary>Gets or sets remaining usable energy as a percentage of beginning-of-life usable energy.</summary>
    [JsonPropertyName("batterySoH")]
    public double? BatterySoH { get; set; }

    /// <summary>Gets or sets the UTC timestamp of the latest battery capacity estimate.</summary>
    [JsonPropertyName("batterySoHTimestamp")]
    public string? BatterySoHTimestamp { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
