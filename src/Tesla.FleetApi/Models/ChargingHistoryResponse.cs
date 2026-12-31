using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Charging history payload. Tesla may wrap events in <c>response</c> or return <c>data</c> at the top level.
/// </summary>
public sealed class ChargingHistoryResponse
{
    /// <summary>Gets or sets events when Tesla uses a <c>data</c> field.</summary>
    public IReadOnlyList<ChargingHistoryEvent>? Data { get; set; }

    /// <summary>Gets or sets the total result count when present. Unofficial payloads use <c>totalResults</c>.</summary>
    [JsonPropertyName("totalResults")]
    public int? TotalResults { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
