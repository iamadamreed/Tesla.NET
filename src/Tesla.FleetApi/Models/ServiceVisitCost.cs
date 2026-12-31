using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Final invoice totals for a service visit.
/// </summary>
public sealed class ServiceVisitCost
{
    /// <summary>Gets or sets the currency.</summary>
    public string? Currency { get; set; }

    /// <summary>Gets or sets the subtotal.</summary>
    public decimal? Subtotal { get; set; }

    /// <summary>Gets or sets tax.</summary>
    public decimal? Tax { get; set; }

    /// <summary>Gets or sets the total.</summary>
    public decimal? Total { get; set; }

    /// <summary>Gets or sets the amount paid.</summary>
    public decimal? Paid { get; set; }

    /// <summary>Gets or sets the amount due.</summary>
    public decimal? Due { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
