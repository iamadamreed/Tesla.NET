using System.Collections.Generic;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Optional filters for <c>GET /api/1/vehicles/{vin}/vehicle_data</c>.
/// </summary>
public sealed class VehicleDataQuery
{
    /// <summary>Gets or sets the <c>endpoints</c> filter. Tesla documents that firmware 2023.38+ requires <c>location_data</c> to fetch location. Unofficial collections join values with <c>;</c>.</summary>
    public IReadOnlyList<string>? Endpoints { get; set; }

}
