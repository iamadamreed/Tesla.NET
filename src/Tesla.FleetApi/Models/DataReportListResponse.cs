using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Historical data-report list. Partner token, North America only.
/// </summary>
public sealed class DataReportListResponse
{
    /// <summary>Gets or sets report requests. An empty list means none exist.</summary>
    public IReadOnlyList<DataReportRequestInfo>? Requests { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
