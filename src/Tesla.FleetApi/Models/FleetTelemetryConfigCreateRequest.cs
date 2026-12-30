using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Unsigned fleet telemetry configuration body posted to
/// <c>POST /api/1/vehicles/fleet_telemetry_config</c>. Prefer the signed JWS path.
/// </summary>
public sealed class FleetTelemetryConfigCreateRequest
{
    /// <summary>Gets or sets the VINs to configure.</summary>
    public required IReadOnlyList<string> Vins { get; set; }

    /// <summary>Gets or sets the telemetry configuration object.</summary>
    public required JsonElement Config { get; set; }
}
