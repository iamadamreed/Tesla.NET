using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// A vehicle option code.
/// </summary>
public sealed class VehicleOption
{
    /// <summary>Gets or sets the option code.</summary>
    public string? Code { get; set; }

    /// <summary>Gets or sets the option name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the option description.</summary>
    public string? Description { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
