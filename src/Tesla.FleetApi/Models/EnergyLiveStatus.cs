using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Live energy-site status. Power is watts; energy is watt hours.
/// </summary>
public sealed class EnergyLiveStatus
{
    /// <summary>Gets or sets solar power.</summary>
    public double? SolarPower { get; set; }

    /// <summary>Gets or sets battery power.</summary>
    public double? BatteryPower { get; set; }

    /// <summary>Gets or sets load power.</summary>
    public double? LoadPower { get; set; }

    /// <summary>Gets or sets grid power.</summary>
    public double? GridPower { get; set; }

    /// <summary>Gets or sets battery percent.</summary>
    public double? PercentageCharged { get; set; }

    /// <summary>Gets or sets remaining energy.</summary>
    public double? EnergyLeft { get; set; }

    /// <summary>Gets or sets grid status.</summary>
    public string? GridStatus { get; set; }

    /// <summary>Gets or sets whether storm mode is active.</summary>
    public bool? StormModeActive { get; set; }

    /// <summary>Gets or sets the status timestamp.</summary>
    public string? Timestamp { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
