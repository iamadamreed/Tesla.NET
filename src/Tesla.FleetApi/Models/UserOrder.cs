using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// An active vehicle order. Official docs omit the response schema.
/// </summary>
public sealed class UserOrder
{
    /// <summary>Gets or sets the order identifier.</summary>
    public string? OrderId { get; set; }

    /// <summary>Gets or sets the VIN when assigned.</summary>
    public string? Vin { get; set; }

    /// <summary>Gets or sets the model code.</summary>
    public string? Model { get; set; }

    /// <summary>Gets or sets the order status.</summary>
    public string? Status { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
