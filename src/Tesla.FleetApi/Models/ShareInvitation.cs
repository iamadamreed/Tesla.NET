using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// An active share invite.
/// </summary>
public sealed class ShareInvitation
{
    /// <summary>Gets or sets the invitation id.</summary>
    public string? Id { get; set; }

    /// <summary>Gets or sets the invitation state.</summary>
    public string? State { get; set; }

    /// <summary>Gets or sets expiry.</summary>
    public string? ExpiresAt { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
