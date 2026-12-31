namespace Tesla.FleetApi.Models;

/// <summary>
/// Query for Wall Connector charge telemetry history.
/// </summary>
public sealed class EnergyTelemetryHistoryQuery
{
    /// <summary>Gets or sets the history kind. Tesla documents <c>charge</c>.</summary>
    public required string Kind { get; set; }

    /// <summary>Gets or sets the start date.</summary>
    public string? StartDate { get; set; }

    /// <summary>Gets or sets the end date.</summary>
    public string? EndDate { get; set; }

    /// <summary>Gets or sets the IANA time zone.</summary>
    public string? TimeZone { get; set; }

}
