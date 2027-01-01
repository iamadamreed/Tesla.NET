using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Vehicle share privacy flags.
/// </summary>
public sealed class GranularAccess
{
    /// <summary>
    /// When true, location is withheld even if <c>vehicle_location</c> was granted.
    /// </summary>
    public bool HidePrivate { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
