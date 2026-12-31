namespace Tesla.FleetApi.Models;

/// <summary>
/// Optional filters for nearby charging sites. Official docs omit these query names; unofficial collections use <c>count</c>, <c>radius</c>, and <c>detail</c>.
/// </summary>
public sealed class NearbyChargingSitesQuery
{
    /// <summary>Gets or sets how many sites to return.</summary>
    public int? Count { get; set; }

    /// <summary>Gets or sets the search radius in miles.</summary>
    public int? Radius { get; set; }

    /// <summary>Gets or sets whether to include site detail.</summary>
    public bool? Detail { get; set; }

}
