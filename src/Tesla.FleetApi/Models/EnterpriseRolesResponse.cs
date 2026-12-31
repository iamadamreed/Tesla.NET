using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Enterprise roles for a VIN.
/// </summary>
public sealed class EnterpriseRolesResponse
{
    /// <summary>Gets or sets roles.</summary>
    public IReadOnlyList<EnterpriseRole>? Roles { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
