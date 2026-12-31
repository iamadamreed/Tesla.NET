using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Pagination metadata used by service history and similar list endpoints.
/// </summary>
public sealed class FleetApiPagination
{
    /// <summary>Gets or sets the previous page, or null.</summary>
    public int? Previous { get; set; }

    /// <summary>Gets or sets the next page, or null when finished.</summary>
    public int? Next { get; set; }

    /// <summary>Gets or sets the current page.</summary>
    public int? Current { get; set; }

    /// <summary>Gets or sets the page size.</summary>
    public int? PerPage { get; set; }

    /// <summary>Gets or sets the total count when Tesla supplies it. Service history documents this as always null.</summary>
    public int? Count { get; set; }

    /// <summary>Gets or sets the page count when Tesla supplies it. Service history documents this as always null.</summary>
    public int? Pages { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
