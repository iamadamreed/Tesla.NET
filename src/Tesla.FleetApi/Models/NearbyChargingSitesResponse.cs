using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Nearby charging sites for a vehicle.
/// </summary>
public sealed class NearbyChargingSitesResponse
{
    /// <summary>Gets or sets congestion sync time.</summary>
    public long? CongestionSyncTimeUtcSecs { get; set; }

    /// <summary>Gets or sets destination chargers.</summary>
    public IReadOnlyList<ChargingSite>? DestinationCharging { get; set; }

    /// <summary>Gets or sets Superchargers.</summary>
    public IReadOnlyList<ChargingSite>? Superchargers { get; set; }

    /// <summary>Gets or sets the response timestamp.</summary>
    public long? Timestamp { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
