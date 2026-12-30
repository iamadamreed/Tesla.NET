using Tesla.Abstractions.Identifiers;
using Tesla.FleetApi.Models;

namespace Tesla.FleetApi;

/// <summary>
/// Typed Tesla Fleet API client for partner setup, vehicle listing, and Fleet Telemetry configuration.
/// </summary>
/// <remarks>
/// This client does not call <c>vehicle_data</c> or <c>wake_up</c>. Ongoing vehicle data belongs on Fleet Telemetry.
/// </remarks>
public interface IFleetApiClient
{
    /// <summary>Registers the partner account for the current region. Requires a partner token.</summary>
    Task RegisterPartnerAsync(string domain, CancellationToken cancellationToken = default);

    /// <summary>Gets the registered public key for a domain. Requires a partner token.</summary>
    Task<PartnerPublicKeyResponse> GetPartnerPublicKeyAsync(string domain, CancellationToken cancellationToken = default);

    /// <summary>Lists vehicles belonging to the account.</summary>
    Task<IReadOnlyList<VehicleSummary>> ListVehiclesAsync(int? page = null, int? perPage = null, CancellationToken cancellationToken = default);

    /// <summary>Creates or updates fleet telemetry configuration. Prefer the signed JWS path.</summary>
    Task<FleetTelemetryConfigCreateResponse> CreateFleetTelemetryConfigAsync(FleetTelemetryConfigCreateRequest request, CancellationToken cancellationToken = default);

    /// <summary>Posts a signed fleet telemetry configuration JWS.</summary>
    Task<FleetTelemetryConfigCreateResponse> CreateFleetTelemetryConfigJwsAsync(FleetTelemetryConfigJwsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Gets the fleet telemetry configuration for a vehicle.</summary>
    Task<FleetTelemetryConfigGetResponse> GetFleetTelemetryConfigAsync(Vin vin, CancellationToken cancellationToken = default);

    /// <summary>Deletes the fleet telemetry configuration for a vehicle.</summary>
    Task DeleteFleetTelemetryConfigAsync(Vin vin, CancellationToken cancellationToken = default);

    /// <summary>Gets recent fleet telemetry errors for a vehicle.</summary>
    Task<IReadOnlyList<FleetTelemetryError>> GetFleetTelemetryErrorsAsync(Vin vin, CancellationToken cancellationToken = default);

    /// <summary>Gets partner-level fleet telemetry errors. Requires a partner token.</summary>
    Task<IReadOnlyList<FleetTelemetryError>> GetPartnerFleetTelemetryErrorsAsync(CancellationToken cancellationToken = default);
}
