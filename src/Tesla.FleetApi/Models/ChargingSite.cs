using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// A nearby Supercharger or destination charger.
/// </summary>
public sealed class ChargingSite
{
    /// <summary>Gets or sets the site name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the site type.</summary>
    public string? Type { get; set; }

    /// <summary>Gets or sets distance in miles.</summary>
    public double? DistanceMiles { get; set; }

    /// <summary>Gets or sets available stalls.</summary>
    public int? AvailableStalls { get; set; }

    /// <summary>Gets or sets total stalls.</summary>
    public int? TotalStalls { get; set; }

    /// <summary>Gets or sets coordinates when present.</summary>
    public ChargingSiteLocation? Location { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
