using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Calendar history for energy or backup.
/// </summary>
public sealed class EnergyCalendarHistoryResponse
{
    /// <summary>Gets or sets the aggregation period.</summary>
    public string? Period { get; set; }

    /// <summary>Gets or sets samples.</summary>
    public IReadOnlyList<EnergyHistoryPoint>? TimeSeries { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
