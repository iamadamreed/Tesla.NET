using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Energy site status summary.
/// </summary>
public sealed class EnergySiteStatus
{
    /// <summary>Gets or sets battery power in watts.</summary>
    public double? BatteryPower { get; set; }

    /// <summary>Gets or sets battery percent.</summary>
    public double? PercentageCharged { get; set; }

    /// <summary>Gets or sets the site name.</summary>
    public string? SiteName { get; set; }

    /// <summary>Gets or sets Storm Watch. Tesla documents this as <c>storm_mode_enabled</c>.</summary>
    public bool? StormModeEnabled { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
