using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// One warranty coverage window.
/// </summary>
public sealed class WarrantyCoverage
{
    /// <summary>Gets or sets the coverage name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets expiry.</summary>
    public string? ExpirationDate { get; set; }

    /// <summary>Gets or sets expiry odometer.</summary>
    public double? ExpirationOdometer { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
