using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Paged service history payload.
/// </summary>
public sealed class ServiceHistoryResponse
{
    /// <summary>Gets or sets visits on this page.</summary>
    public IReadOnlyList<ServiceVisit>? ServiceVisits { get; set; }

    /// <summary>Gets or sets pagination. Read until <c>next</c> is null.</summary>
    public FleetApiPagination? Pagination { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
