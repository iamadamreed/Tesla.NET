using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Normalized charging history page returned by the client.
/// </summary>
public sealed class ChargingHistoryPage
{
    /// <summary>Gets or sets the events on this page.</summary>
    public IReadOnlyList<ChargingHistoryEvent> Events { get; set; } = [];

    /// <summary>Gets or sets the total result count when Tesla supplies it.</summary>
    public int? TotalResults { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
