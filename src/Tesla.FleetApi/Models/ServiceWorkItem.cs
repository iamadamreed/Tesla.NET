using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Work performed on a service visit.
/// </summary>
public sealed class ServiceWorkItem
{
    /// <summary>Gets or sets the correction code.</summary>
    public string? CorrectionCode { get; set; }

    /// <summary>Gets or sets the work description.</summary>
    public string? Description { get; set; }

    /// <summary>Gets or sets the pay type.</summary>
    public string? PayType { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
