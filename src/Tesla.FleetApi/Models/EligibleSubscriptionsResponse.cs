using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Eligible subscriptions for a VIN.
/// </summary>
public sealed class EligibleSubscriptionsResponse
{
    /// <summary>Gets or sets eligible subscriptions.</summary>
    public IReadOnlyList<VehicleSubscription>? Subscriptions { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
