using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Vehicle data payload. Live <c>vehicle_data</c> can include drive state; cached data is a subset.
/// </summary>
public sealed class VehicleDataResponse
{
    /// <summary>Gets or sets the numeric vehicle id.</summary>
    public long? Id { get; set; }

    /// <summary>Gets or sets the vehicle id.</summary>
    public long? VehicleId { get; set; }

    /// <summary>Gets or sets the VIN.</summary>
    public string? Vin { get; set; }

    /// <summary>Gets or sets the display name.</summary>
    public string? DisplayName { get; set; }

    /// <summary>Gets or sets connectivity state.</summary>
    public string? State { get; set; }

    /// <summary>Gets or sets charge state.</summary>
    public VehicleChargeState? ChargeState { get; set; }

    /// <summary>Gets or sets climate state.</summary>
    public VehicleClimateState? ClimateState { get; set; }

    /// <summary>Gets or sets drive state when present.</summary>
    public VehicleDriveState? DriveState { get; set; }

    /// <summary>Gets or sets GUI settings.</summary>
    public VehicleGuiSettings? GuiSettings { get; set; }

    /// <summary>Gets or sets vehicle state.</summary>
    public VehicleVehicleState? VehicleState { get; set; }

    /// <summary>Gets or sets vehicle configuration.</summary>
    public VehicleConfig? VehicleConfig { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
