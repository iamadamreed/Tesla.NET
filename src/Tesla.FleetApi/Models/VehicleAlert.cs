using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// A recent vehicle alert.
/// </summary>
public sealed class VehicleAlert
{
    /// <summary>Gets or sets the alert name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the alert time.</summary>
    public string? Time { get; set; }

    /// <summary>Gets or sets the audience.</summary>
    public IReadOnlyList<string>? Audience { get; set; }

    /// <summary>Gets or sets user-facing text.</summary>
    public string? UserText { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
