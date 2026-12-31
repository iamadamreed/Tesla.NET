using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Warranty information for a vehicle. Official docs omit query parameters and the response schema.
/// </summary>
public sealed class WarrantyDetailsResponse
{
    /// <summary>Gets or sets the VIN.</summary>
    public string? Vin { get; set; }

    /// <summary>Gets or sets coverage windows when present.</summary>
    public IReadOnlyList<WarrantyCoverage>? Coverages { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
