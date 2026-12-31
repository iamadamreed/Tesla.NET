using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// An enterprise role on a vehicle.
/// </summary>
public sealed class EnterpriseRole
{
    /// <summary>Gets or sets the role name.</summary>
    public string? Role { get; set; }

    /// <summary>Gets or sets the role holder email when present.</summary>
    public string? Email { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
