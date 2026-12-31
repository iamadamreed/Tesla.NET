using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Live Wall Connector and Wall Box status.
/// </summary>
public sealed class EnergyChargerLiveStatus
{
    /// <summary>Gets or sets Wall Connector power in watts.</summary>
    public double? WallConnectorPower { get; set; }

    /// <summary>Gets or sets Wall Boxes.</summary>
    public IReadOnlyList<EnergyWallBoxStatus>? WallBoxes { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
