using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// A business charging session. Official docs omit the response schema.
/// </summary>
public sealed class ChargingSession
{
    /// <summary>Gets or sets the VIN.</summary>
    public string? Vin { get; set; }

    /// <summary>Gets or sets the session start.</summary>
    public string? StartTime { get; set; }

    /// <summary>Gets or sets the session end.</summary>
    public string? EndTime { get; set; }

    /// <summary>Gets or sets energy delivered.</summary>
    public double? EnergyKwh { get; set; }

    /// <summary>Gets or sets session cost when present.</summary>
    public decimal? Cost { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
