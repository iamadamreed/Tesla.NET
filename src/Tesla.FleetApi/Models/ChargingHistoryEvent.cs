using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// One charging-history event. Official docs omit the response schema.
/// </summary>
public sealed class ChargingHistoryEvent
{
    /// <summary>Gets or sets the session or event id used to fetch an invoice.</summary>
    public string? SessionId { get; set; }

    /// <summary>Gets or sets the VIN.</summary>
    public string? Vin { get; set; }

    /// <summary>Gets or sets the session start.</summary>
    public string? ChargeStartDateTime { get; set; }

    /// <summary>Gets or sets the session end.</summary>
    public string? ChargeStopDateTime { get; set; }

    /// <summary>Gets or sets the site name.</summary>
    public string? SiteLocationName { get; set; }

    /// <summary>Gets or sets energy added.</summary>
    public double? EnergyAddedKwh { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
