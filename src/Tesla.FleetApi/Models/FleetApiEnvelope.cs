using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Standard Tesla Fleet API response envelope.
/// </summary>
/// <typeparam name="T">The response payload type.</typeparam>
public sealed class FleetApiEnvelope<T>
{
    /// <summary>Gets or sets the response payload.</summary>
    public T? Response { get; set; }

    /// <summary>Gets or sets Tesla's short error string.</summary>
    public string? Error { get; set; }

    /// <summary>Gets or sets Tesla's long error description.</summary>
    public string? ErrorDescription { get; set; }

    /// <summary>Gets or sets pagination count when Tesla includes it.</summary>
    public int? Count { get; set; }

    /// <summary>Gets or sets field-level validation messages from HTTP 422 responses.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>>? Messages { get; set; }

    /// <summary>Gets or sets extra envelope fields.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
