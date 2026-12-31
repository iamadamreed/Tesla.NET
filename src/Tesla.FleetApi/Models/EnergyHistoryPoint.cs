using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// One energy, backup, or charge history sample. Extra Tesla fields are preserved.
/// </summary>
public sealed class EnergyHistoryPoint
{
    /// <summary>Gets or sets the sample timestamp.</summary>
    public string? Timestamp { get; set; }

    /// <summary>Gets or sets solar energy in watt hours when present.</summary>
    public double? SolarEnergyExported { get; set; }

    /// <summary>Gets or sets battery energy exported.</summary>
    public double? BatteryEnergyExported { get; set; }

    /// <summary>Gets or sets grid energy imported.</summary>
    public double? GridEnergyImported { get; set; }

    /// <summary>Gets or sets backup duration in seconds when present.</summary>
    public double? Duration { get; set; }

    /// <summary>Gets or sets Wall Connector energy in watt hours when present.</summary>
    public double? ChargeEnergyAdded { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
