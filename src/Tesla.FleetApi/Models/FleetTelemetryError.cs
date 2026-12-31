using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// A fleet telemetry error reported after configuration.
/// </summary>
public sealed class FleetTelemetryError
{
    /// <summary>Gets or sets when Tesla recorded the error.</summary>
    public string? CreatedAt { get; set; }

    /// <summary>Gets or sets the published error name.</summary>
    public string? ErrorName { get; set; }

    /// <summary>Gets or sets the telemetry hostname associated with the error.</summary>
    public string? Hostname { get; set; }

    /// <summary>Gets or sets the telemetry port associated with the error.</summary>
    public int? Port { get; set; }

    /// <summary>Gets or sets the Tesla transaction identifier.</summary>
    [JsonPropertyName("txID")]
    public string? TxID { get; set; }

    /// <summary>Gets or sets the error name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the error body.</summary>
    public string? Error { get; set; }

    /// <summary>Gets or sets the VIN.</summary>
    public string? Vin { get; set; }

    /// <summary>Gets or sets extra fields.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
