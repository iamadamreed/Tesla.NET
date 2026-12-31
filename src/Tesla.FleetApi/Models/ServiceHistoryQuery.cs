namespace Tesla.FleetApi.Models;

/// <summary>
/// Paging options for vehicle service history.
/// </summary>
public sealed class ServiceHistoryQuery
{
    /// <summary>Gets or sets the 1-based page number.</summary>
    public int? Page { get; set; }

    /// <summary>Gets or sets the page size. Tesla documents 1 to 50, default 20.</summary>
    public int? PerPage { get; set; }

}
