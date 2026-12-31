using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Live status for a Wall Box.
/// </summary>
public sealed class EnergyWallBoxStatus
{
    /// <summary>Gets or sets charger state.</summary>
    public string? ChargerState { get; set; }

    /// <summary>Gets or sets charger power in watts.</summary>
    public double? ChargerPowerWatts { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
