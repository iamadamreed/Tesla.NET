using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// A finished service visit from service history.
/// </summary>
public sealed class ServiceVisit
{
    /// <summary>Gets or sets the visit id used for de-duplication.</summary>
    public string? ServiceVisitId { get; set; }

    /// <summary>Gets or sets the VIN.</summary>
    public string? Vin { get; set; }

    /// <summary>Gets or sets delivered or diverted.</summary>
    public string? Status { get; set; }

    /// <summary>Gets or sets the visit type.</summary>
    public string? VisitType { get; set; }

    /// <summary>Gets or sets the UTC completion time.</summary>
    public string? CompletedAt { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
