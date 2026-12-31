using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Charge-state block from vehicle data.
/// </summary>
public sealed class VehicleChargeState
{
    /// <summary>Gets or sets the battery percent.</summary>
    public int? BatteryLevel { get; set; }

    /// <summary>Gets or sets the usable battery percent.</summary>
    public int? UsableBatteryLevel { get; set; }

    /// <summary>Gets or sets the charging state.</summary>
    public string? ChargingState { get; set; }

    /// <summary>Gets or sets the charge limit percent.</summary>
    public int? ChargeLimitSoc { get; set; }

    /// <summary>Gets or sets energy added in kWh.</summary>
    public double? ChargeEnergyAdded { get; set; }

    /// <summary>Gets or sets charger power.</summary>
    public int? ChargerPower { get; set; }

    /// <summary>Gets or sets the block timestamp in milliseconds.</summary>
    public long? Timestamp { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
