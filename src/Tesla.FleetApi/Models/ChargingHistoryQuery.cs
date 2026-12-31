namespace Tesla.FleetApi.Models;

/// <summary>
/// Filters for paginated charging history. Official docs say the endpoint is paginated but omit parameter names; unofficial collections use these camelCase query keys.
/// </summary>
public sealed class ChargingHistoryQuery
{
    /// <summary>Gets or sets an optional VIN filter.</summary>
    public string? Vin { get; set; }

    /// <summary>Gets or sets the inclusive start time.</summary>
    public string? StartTime { get; set; }

    /// <summary>Gets or sets the inclusive end time.</summary>
    public string? EndTime { get; set; }

    /// <summary>Gets or sets the page number.</summary>
    public int? PageNo { get; set; }

    /// <summary>Gets or sets the page size.</summary>
    public int? PageSize { get; set; }

    /// <summary>Gets or sets the sort field.</summary>
    public string? SortBy { get; set; }

    /// <summary>Gets or sets the sort order.</summary>
    public string? SortOrder { get; set; }

}
