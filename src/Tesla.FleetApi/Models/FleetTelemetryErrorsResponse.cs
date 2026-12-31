using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Wrapper returned by Tesla for fleet telemetry error endpoints.
/// </summary>
/// <remarks>
/// Live Fleet API responses use <c>{"response":{"fleet_telemetry_errors":[...]}}</c>, not a bare array.
/// </remarks>
public sealed class FleetTelemetryErrorsResponse
{
    /// <summary>Gets or sets the reported telemetry errors.</summary>
    public IReadOnlyList<FleetTelemetryError>? FleetTelemetryErrors { get; set; }

    /// <summary>Gets or sets extra fields.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
