namespace Tesla.FleetApi.Models;

/// <summary>
/// Filters for business charging sessions. Official docs omit parameter names; unofficial collections use these keys.
/// </summary>
public sealed class ChargingSessionsQuery
{
    /// <summary>Gets or sets an optional VIN filter.</summary>
    public string? Vin { get; set; }

    /// <summary>Gets or sets the start date.</summary>
    public string? DateFrom { get; set; }

    /// <summary>Gets or sets the end date.</summary>
    public string? DateTo { get; set; }

    /// <summary>Gets or sets the maximum number of sessions.</summary>
    public int? Limit { get; set; }

    /// <summary>Gets or sets the result offset.</summary>
    public int? Offset { get; set; }

}
