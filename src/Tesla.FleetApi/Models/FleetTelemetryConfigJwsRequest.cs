using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Signed fleet telemetry configuration posted to <c>POST /api/1/vehicles/fleet_telemetry_config_jws</c>.
/// </summary>
public sealed class FleetTelemetryConfigJwsRequest
{
    /// <summary>Gets or sets the VINs to configure.</summary>
    public required IReadOnlyList<string> Vins { get; set; }

    /// <summary>Gets or sets the Tesla.SS256 JWS token.</summary>
    public required string Token { get; set; }
}
