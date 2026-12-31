using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Account summary from <c>GET /api/1/users/me</c>. Official docs omit the response schema.
/// </summary>
public sealed class UserMeResponse
{
    /// <summary>Gets or sets the account email.</summary>
    public string? Email { get; set; }

    /// <summary>Gets or sets the account display name.</summary>
    public string? FullName { get; set; }

    /// <summary>Gets or sets the profile image URL.</summary>
    public string? ProfileImageUrl { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
