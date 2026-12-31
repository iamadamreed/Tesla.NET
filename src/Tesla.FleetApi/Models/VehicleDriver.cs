using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// An allowed driver for a vehicle.
/// </summary>
public sealed class VehicleDriver
{
    /// <summary>Gets or sets the driver user id.</summary>
    public long? UserId { get; set; }

    /// <summary>Gets or sets the share user id.</summary>
    public long? ShareUserId { get; set; }

    /// <summary>Gets or sets the first name.</summary>
    public string? DriverFirstName { get; set; }

    /// <summary>Gets or sets the last name.</summary>
    public string? DriverLastName { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
