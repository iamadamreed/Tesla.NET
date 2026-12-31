using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Region lookup from <c>GET /api/1/users/region</c>.
/// </summary>
public sealed class UserRegionResponse
{
    /// <summary>Gets or sets Tesla's region code, for example <c>na</c> or <c>eu</c>.</summary>
    public string? Region { get; set; }

    /// <summary>Gets or sets the Fleet API base URL for this user.</summary>
    public string? FleetApiBaseUrl { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
