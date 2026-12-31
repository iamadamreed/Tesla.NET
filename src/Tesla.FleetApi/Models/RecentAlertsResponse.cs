using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Recent alerts wrapper. Official docs omit the response schema.
/// </summary>
public sealed class RecentAlertsResponse
{
    /// <summary>Gets or sets the alerts.</summary>
    public IReadOnlyList<VehicleAlert>? RecentAlerts { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
