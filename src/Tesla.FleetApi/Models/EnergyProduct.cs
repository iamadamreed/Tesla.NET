using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// A product mapped to the user, including vehicles and energy sites.
/// </summary>
public sealed class EnergyProduct
{
    /// <summary>Gets or sets the product id.</summary>
    public long? Id { get; set; }

    /// <summary>Gets or sets the energy site id when this product is an energy site.</summary>
    public long? EnergySiteId { get; set; }

    /// <summary>Gets or sets the resource type, for example battery or solar.</summary>
    public string? ResourceType { get; set; }

    /// <summary>Gets or sets the site name.</summary>
    public string? SiteName { get; set; }

    /// <summary>Gets or sets the VIN when this product is a vehicle.</summary>
    public string? Vin { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
