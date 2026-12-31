using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// A historical data-report request.
/// </summary>
public sealed class DataReportRequestInfo
{
    /// <summary>Gets or sets the report id.</summary>
    public string? Id { get; set; }

    /// <summary>Gets or sets the report status.</summary>
    public string? Status { get; set; }

    /// <summary>Gets or sets when the report was requested.</summary>
    public string? CreatedAt { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
