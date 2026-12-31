using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Configured tariff. Tesla Electric sites return an empty 200.
/// </summary>
public sealed class EnergyTariffRate
{
    /// <summary>Gets or sets the utility.</summary>
    public string? Utility { get; set; }

    /// <summary>Gets or sets the plan name.</summary>
    public string? PlanName { get; set; }

    /// <summary>Gets or sets the currency.</summary>
    public string? Currency { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
