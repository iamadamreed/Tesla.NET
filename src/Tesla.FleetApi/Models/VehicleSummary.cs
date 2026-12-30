using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Vehicle summary returned by <c>GET /api/1/vehicles</c>.
/// </summary>
public sealed class VehicleSummary
{
    /// <summary>Gets or sets the numeric vehicle id.</summary>
    public long Id { get; set; }

    /// <summary>Gets or sets the vehicle id used by some Owner API responses.</summary>
    public long? VehicleId { get; set; }

    /// <summary>Gets or sets the VIN.</summary>
    public string? Vin { get; set; }

    /// <summary>Gets or sets the display name.</summary>
    public string? DisplayName { get; set; }

    /// <summary>Gets or sets the connectivity state: online, asleep, or offline.</summary>
    public string? State { get; set; }

    /// <summary>Gets or sets the vehicle color.</summary>
    public string? Color { get; set; }

    /// <summary>Gets or sets the access type, for example OWNER.</summary>
    public string? AccessType { get; set; }

    /// <summary>Gets or sets whether the vehicle is in service.</summary>
    public bool? InService { get; set; }

    /// <summary>Gets or sets API version.</summary>
    public int? ApiVersion { get; set; }

    /// <summary>Gets or sets granular access flags.</summary>
    public GranularAccess? GranularAccess { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
