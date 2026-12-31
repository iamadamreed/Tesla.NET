using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Eligible upgrades for a VIN.
/// </summary>
public sealed class EligibleUpgradesResponse
{
    /// <summary>Gets or sets eligible upgrades.</summary>
    public IReadOnlyList<VehicleUpgrade>? Upgrades { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
