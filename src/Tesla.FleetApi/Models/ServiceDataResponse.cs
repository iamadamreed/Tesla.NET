using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Service status for a vehicle. Official docs omit the response schema.
/// </summary>
public sealed class ServiceDataResponse
{
    /// <summary>Gets or sets the service status when present.</summary>
    public string? ServiceStatus { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
