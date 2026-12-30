using Telemetry.VehicleAlerts;
using Telemetry.VehicleConnectivity;
using Telemetry.VehicleData;
using Telemetry.VehicleError;
using Telemetry.VehicleMetrics;

namespace Tesla.Telemetry;

/// <summary>
/// A parsed Fleet Telemetry server output record.
/// </summary>
public sealed class FleetTelemetryRecord
{
    /// <summary>Gets the record kind.</summary>
    public required FleetTelemetryRecordKind Kind { get; init; }

    /// <summary>Gets the VIN when present.</summary>
    public string? Vin { get; init; }

    /// <summary>Gets the vehicle-data payload when <see cref="Kind"/> is <see cref="FleetTelemetryRecordKind.VehicleData"/>.</summary>
    public Payload? VehicleData { get; init; }

    /// <summary>Gets alerts when <see cref="Kind"/> is <see cref="FleetTelemetryRecordKind.Alerts"/>.</summary>
    public VehicleAlerts? Alerts { get; init; }

    /// <summary>Gets errors when <see cref="Kind"/> is <see cref="FleetTelemetryRecordKind.Errors"/>.</summary>
    public VehicleErrors? Errors { get; init; }

    /// <summary>Gets connectivity when <see cref="Kind"/> is <see cref="FleetTelemetryRecordKind.Connectivity"/>.</summary>
    public VehicleConnectivity? Connectivity { get; init; }

    /// <summary>Gets metrics when <see cref="Kind"/> is <see cref="FleetTelemetryRecordKind.Metrics"/>.</summary>
    public VehicleMetrics? Metrics { get; init; }
}
