using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Vehicles skipped during telemetry configuration.
/// </summary>
public sealed class FleetTelemetrySkippedVehicles
{
    /// <summary>Gets or sets VINs missing the virtual key.</summary>
    public IReadOnlyList<string>? MissingKey { get; set; }

    /// <summary>Gets or sets VINs with unsupported hardware.</summary>
    public IReadOnlyList<string>? UnsupportedHardware { get; set; }

    /// <summary>Gets or sets VINs with unsupported firmware.</summary>
    public IReadOnlyList<string>? UnsupportedFirmware { get; set; }

    /// <summary>Gets or sets VINs that already have the maximum configurations.</summary>
    public IReadOnlyList<string>? MaxConfigs { get; set; }

    /// <summary>Gets or sets extra skip reasons.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
