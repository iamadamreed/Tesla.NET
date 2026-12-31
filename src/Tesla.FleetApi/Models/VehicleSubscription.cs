using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// An eligible vehicle subscription.
/// </summary>
public sealed class VehicleSubscription
{
    /// <summary>Gets or sets the subscription name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets whether the vehicle is eligible.</summary>
    public bool? Eligible { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
