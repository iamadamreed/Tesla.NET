using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// One service visit including work items and cost.
/// </summary>
public sealed class ServiceVisitDetail
{
    /// <summary>Gets or sets the visit id.</summary>
    public string? ServiceVisitId { get; set; }

    /// <summary>Gets or sets the VIN.</summary>
    public string? Vin { get; set; }

    /// <summary>Gets or sets the visit status.</summary>
    public string? Status { get; set; }

    /// <summary>Gets or sets the visit type.</summary>
    public string? VisitType { get; set; }

    /// <summary>Gets or sets the UTC completion time.</summary>
    public string? CompletedAt { get; set; }

    /// <summary>Gets or sets work items.</summary>
    public IReadOnlyList<ServiceWorkItem>? WorkItems { get; set; }

    /// <summary>Gets or sets invoice totals, or null when unavailable.</summary>
    public ServiceVisitCost? Cost { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
