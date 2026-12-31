using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Charging sessions payload.
/// </summary>
public sealed class ChargingSessionsResponse
{
    /// <summary>Gets or sets sessions.</summary>
    public IReadOnlyList<ChargingSession>? Sessions { get; set; }

    /// <summary>Gets or sets sessions when Tesla uses a <c>data</c> field.</summary>
    public IReadOnlyList<ChargingSession>? Data { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
