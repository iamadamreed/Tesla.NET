using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Partner public-key lookup response.
/// </summary>
public sealed class PartnerPublicKeyResponse
{
    /// <summary>Gets or sets the PEM public key.</summary>
    public string? PublicKey { get; set; }

    /// <summary>Gets or sets the account name.</summary>
    public string? AccountName { get; set; }

    /// <summary>Gets or sets extra fields.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
