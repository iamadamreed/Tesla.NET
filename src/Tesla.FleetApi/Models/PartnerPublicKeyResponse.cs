using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Partner public-key lookup response.
/// </summary>
public sealed class PartnerPublicKeyResponse
{
    /// <summary>
    /// Gets or sets the partner public key.
    /// </summary>
    /// <remarks>
    /// Live Fleet API responses return an uncompressed P-256 point as hex, for example a value starting with <c>04</c>.
    /// Use <see cref="ToSubjectPublicKeyInfoPem"/> to compare it with a hosted PEM file.
    /// </remarks>
    public string? PublicKey { get; set; }

    /// <summary>Gets or sets the partner application name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets extra fields.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }

    /// <summary>
    /// Converts <see cref="PublicKey"/> from a hex uncompressed P-256 point to a SubjectPublicKeyInfo PEM.
    /// </summary>
    /// <returns>The PEM encoding, or <see langword="null"/> when <see cref="PublicKey"/> is empty.</returns>
    public string? ToSubjectPublicKeyInfoPem()
    {
        if (string.IsNullOrWhiteSpace(PublicKey))
        {
            return null;
        }

        return TeslaPartnerPublicKey.ToSubjectPublicKeyInfoPem(PublicKey);
    }
}
