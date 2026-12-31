using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Estimated backup runtime.
/// </summary>
public sealed class EnergyBackupTimeRemaining
{
    /// <summary>Gets or sets estimated hours. Tesla documents 42 as no load.</summary>
    public double? TimeRemainingHours { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
