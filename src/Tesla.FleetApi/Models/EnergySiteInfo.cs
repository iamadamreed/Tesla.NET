using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Energy site configuration.
/// </summary>
public sealed class EnergySiteInfo
{
    /// <summary>Gets or sets the site id.</summary>
    public string? Id { get; set; }

    /// <summary>Gets or sets the site name.</summary>
    public string? SiteName { get; set; }

    /// <summary>Gets or sets backup reserve percent.</summary>
    public int? BackupReservePercent { get; set; }

    /// <summary>Gets or sets autonomous or self_consumption.</summary>
    public string? DefaultRealMode { get; set; }

    /// <summary>Gets or sets nameplate power in watts.</summary>
    public int? NameplatePower { get; set; }

    /// <summary>Gets or sets nameplate energy in watt hours.</summary>
    public int? NameplateEnergy { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
