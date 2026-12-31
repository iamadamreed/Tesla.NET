using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Wall Connector charge telemetry history.
/// </summary>
public sealed class EnergyTelemetryHistoryResponse
{
    /// <summary>Gets or sets samples.</summary>
    public IReadOnlyList<EnergyHistoryPoint>? TimeSeries { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
