using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Flexible charging-history envelope covering both wrapped and unwrapped Tesla payloads.
/// </summary>
public sealed class ChargingHistoryEnvelope
{
    /// <summary>Gets or sets the wrapped payload.</summary>
    public ChargingHistoryResponse? Response { get; set; }

    /// <summary>Gets or sets top-level events.</summary>
    public IReadOnlyList<ChargingHistoryEvent>? Data { get; set; }

    /// <summary>Gets or sets the top-level total. Unofficial payloads use <c>totalResults</c>.</summary>
    [JsonPropertyName("totalResults")]
    public int? TotalResults { get; set; }

    /// <summary>Gets or sets the envelope count.</summary>
    public int? Count { get; set; }

    /// <summary>Gets or sets Tesla's short error string.</summary>
    public string? Error { get; set; }

    /// <summary>Gets or sets Tesla's long error description.</summary>
    public string? ErrorDescription { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
