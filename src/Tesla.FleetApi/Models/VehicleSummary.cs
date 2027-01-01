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

    /// <summary>Gets or sets the account user id when Tesla includes it.</summary>
    public long? UserId { get; set; }

    /// <summary>Gets or sets vehicle tokens returned by some vehicle list and vehicle responses.</summary>
    public IReadOnlyList<string>? Tokens { get; set; }

    /// <summary>Gets or sets the string form of <see cref="Id"/>.</summary>
    public string? IdS { get; set; }

    /// <summary>Gets or sets whether calendar sync is enabled.</summary>
    public bool? CalendarEnabled { get; set; }

    /// <summary>Gets or sets the backseat token when present.</summary>
    public string? BackseatToken { get; set; }

    /// <summary>Gets or sets when the backseat token was last updated.</summary>
    public long? BackseatTokenUpdatedAt { get; set; }

    /// <summary>Gets or sets comma-separated option codes when Tesla includes them.</summary>
    public string? OptionCodes { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
