using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Request body for <c>POST /api/1/vehicles/fleet_status</c>.
/// </summary>
public sealed class FleetStatusRequest
{
    /// <summary>Gets or sets the VINs to inspect.</summary>
    public required IReadOnlyList<string> Vins { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
