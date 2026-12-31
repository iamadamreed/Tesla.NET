namespace Tesla.FleetApi.Models;

/// <summary>
/// Query for energy or backup calendar history.
/// </summary>
public sealed class EnergyCalendarHistoryQuery
{
    /// <summary>Gets or sets <c>energy</c> or <c>backup</c>.</summary>
    public required string Kind { get; set; }

    /// <summary>Gets or sets the start date.</summary>
    public string? StartDate { get; set; }

    /// <summary>Gets or sets the end date.</summary>
    public string? EndDate { get; set; }

    /// <summary>Gets or sets the aggregation period.</summary>
    public string? Period { get; set; }

    /// <summary>Gets or sets the IANA time zone.</summary>
    public string? TimeZone { get; set; }

}
