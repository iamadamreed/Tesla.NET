using Tesla.Abstractions.Identifiers;
using Tesla.FleetApi.Models;

namespace Tesla.FleetApi;

/// <summary>
/// Typed Tesla Fleet API client for partner setup, read-only REST, and Fleet Telemetry configuration.
/// </summary>
/// <remarks>
/// This client does not call <c>wake_up</c> or vehicle command endpoints. Ongoing vehicle data belongs on Fleet Telemetry.
/// <see cref="GetVehicleDataAsync"/> is a live, billable read and must not be polled.
/// </remarks>
public interface IFleetApiClient
{
    /// <summary>Registers the partner account for the current region. Requires a partner token.</summary>
    Task RegisterPartnerAsync(string domain, CancellationToken cancellationToken = default);

    /// <summary>Gets the registered public key for a domain. Requires a partner token.</summary>
    Task<PartnerPublicKeyResponse> GetPartnerPublicKeyAsync(string domain, CancellationToken cancellationToken = default);

    /// <summary>Gets partner-level fleet telemetry errors. Requires a partner token.</summary>
    Task<IReadOnlyList<FleetTelemetryError>> GetPartnerFleetTelemetryErrorsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets VINs that have fleet telemetry errors. Requires a partner token.</summary>
    Task<IReadOnlyList<string>> GetPartnerFleetTelemetryErrorVinsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the authenticated user's account summary. Requires <c>user_data</c>.</summary>
    Task<UserMeResponse> GetUserMeAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the authenticated user's active orders.</summary>
    Task<IReadOnlyList<UserOrder>> GetUserOrdersAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the authenticated user's region and Fleet API base URL.</summary>
    Task<UserRegionResponse> GetUserRegionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets user feature flags from <c>GET /api/1/users/feature_config</c>.
    /// </summary>
    /// <remarks>
    /// Tesla's official user-endpoints page does not list this path. The client includes it because unofficial collections document it and callers asked for it.
    /// </remarks>
    Task<FeatureConfigResponse> GetUserFeatureConfigAsync(CancellationToken cancellationToken = default);

    /// <summary>Lists vehicles belonging to the account.</summary>
    Task<IReadOnlyList<VehicleSummary>> ListVehiclesAsync(int? page = null, int? perPage = null, CancellationToken cancellationToken = default);

    /// <summary>Gets one vehicle by VIN.</summary>
    Task<VehicleSummary> GetVehicleAsync(Vin vin, CancellationToken cancellationToken = default);

    /// <summary>
    /// Makes a live call to the vehicle for realtime data.
    /// </summary>
    /// <remarks>
    /// This method does not send <c>wake_up</c>. If the vehicle is asleep Tesla returns 408.
    /// Do not poll this endpoint; each call is live and billable and can keep the car awake. Prefer Fleet Telemetry for ongoing data.
    /// Firmware 2023.38+ requires <c>location_data</c> in <paramref name="query"/> to fetch location.
    /// </remarks>
    Task<VehicleDataResponse> GetVehicleDataAsync(Vin vin, VehicleDataQuery? query = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the last vehicle data Tesla cached. This never wakes the vehicle and never includes drive state or location.
    /// </summary>
    Task<VehicleDataResponse> GetVehicleDataCachedAsync(Vin vin, CancellationToken cancellationToken = default);

    /// <summary>Gets whether mobile access is enabled for the vehicle.</summary>
    Task<bool> GetMobileEnabledAsync(Vin vin, CancellationToken cancellationToken = default);

    /// <summary>Gets charging sites near the vehicle. Requires the vehicle to report location.</summary>
    Task<NearbyChargingSitesResponse> GetNearbyChargingSitesAsync(Vin vin, NearbyChargingSitesQuery? query = null, CancellationToken cancellationToken = default);

    /// <summary>Gets firmware release notes.</summary>
    Task<ReleaseNotesResponse> GetReleaseNotesAsync(Vin vin, ReleaseNotesQuery? query = null, CancellationToken cancellationToken = default);

    /// <summary>Gets vehicle service status.</summary>
    Task<ServiceDataResponse> GetServiceDataAsync(Vin vin, CancellationToken cancellationToken = default);

    /// <summary>Gets allowed drivers. Owner accounts only.</summary>
    Task<IReadOnlyList<VehicleDriver>> GetDriversAsync(Vin vin, CancellationToken cancellationToken = default);

    /// <summary>
    /// Posts a read-only fleet status lookup for the given VINs.
    /// </summary>
    Task<FleetStatusResponse> GetFleetStatusAsync(IReadOnlyList<string> vins, CancellationToken cancellationToken = default);

    /// <summary>Gets recent vehicle alerts.</summary>
    Task<RecentAlertsResponse> GetRecentAlertsAsync(Vin vin, CancellationToken cancellationToken = default);

    /// <summary>Gets paged service history, newest first.</summary>
    Task<ServiceHistoryResponse> GetServiceHistoryAsync(Vin vin, ServiceHistoryQuery? query = null, CancellationToken cancellationToken = default);

    /// <summary>Gets one service visit, including work items and cost when available.</summary>
    Task<ServiceVisitDetail> GetServiceHistoryVisitAsync(Vin vin, string serviceVisitId, CancellationToken cancellationToken = default);

    /// <summary>Gets paged share invitations.</summary>
    Task<InvitationsResponse> GetInvitationsAsync(Vin vin, InvitationsQuery? query = null, CancellationToken cancellationToken = default);

    /// <summary>Lists historical data-report requests. Partner token, North America only.</summary>
    Task<DataReportListResponse> GetDataReportsAsync(Vin vin, CancellationToken cancellationToken = default);

    /// <summary>Gets vehicle specifications. Partner token and <c>vehicle_specs</c>; billable.</summary>
    Task<VehicleSpecsResponse> GetVehicleSpecsAsync(Vin vin, CancellationToken cancellationToken = default);

    /// <summary>Gets vehicle option details.</summary>
    Task<VehicleOptionsResponse> GetVehicleOptionsAsync(Vin vin, CancellationToken cancellationToken = default);

    /// <summary>Gets warranty details. Official docs omit the <c>vin</c> query; the client sends it.</summary>
    Task<WarrantyDetailsResponse> GetWarrantyDetailsAsync(Vin vin, CancellationToken cancellationToken = default);

    /// <summary>Gets eligible subscriptions for a VIN.</summary>
    Task<EligibleSubscriptionsResponse> GetEligibleSubscriptionsAsync(Vin vin, CancellationToken cancellationToken = default);

    /// <summary>Gets eligible upgrades for a VIN.</summary>
    Task<EligibleUpgradesResponse> GetEligibleUpgradesAsync(Vin vin, CancellationToken cancellationToken = default);

    /// <summary>Gets enterprise roles for a VIN.</summary>
    Task<EnterpriseRolesResponse> GetEnterpriseRolesAsync(Vin vin, CancellationToken cancellationToken = default);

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

    /// <summary>Gets paginated charging history. Requires <c>vehicle_charging_cmds</c>.</summary>
    Task<ChargingHistoryPage> GetChargingHistoryAsync(ChargingHistoryQuery? query = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a charging invoice PDF as a stream. The caller owns and must dispose the stream.
    /// </summary>
    Task<Stream> GetChargingInvoiceAsync(string invoiceId, CancellationToken cancellationToken = default);

    /// <summary>Gets charging sessions for business fleet owners.</summary>
    Task<ChargingSessionsResponse> GetChargingSessionsAsync(ChargingSessionsQuery? query = null, CancellationToken cancellationToken = default);

    /// <summary>Lists products mapped to the user, including energy sites.</summary>
    Task<IReadOnlyList<EnergyProduct>> GetProductsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets energy site configuration.</summary>
    Task<EnergySiteInfo> GetEnergySiteInfoAsync(long energySiteId, CancellationToken cancellationToken = default);

    /// <summary>Gets live energy site status.</summary>
    Task<EnergyLiveStatus> GetEnergyLiveStatusAsync(long energySiteId, CancellationToken cancellationToken = default);

    /// <summary>Gets the energy site status summary.</summary>
    Task<EnergySiteStatus> GetEnergySiteStatusAsync(long energySiteId, CancellationToken cancellationToken = default);

    /// <summary>Gets estimated backup hours remaining. Returns 408 when the site is offline.</summary>
    Task<EnergyBackupTimeRemaining> GetEnergyBackupTimeRemainingAsync(long energySiteId, CancellationToken cancellationToken = default);

    /// <summary>Gets live Wall Connector and Wall Box status.</summary>
    Task<EnergyChargerLiveStatus> GetEnergyChargerLiveStatusAsync(long energySiteId, CancellationToken cancellationToken = default);

    /// <summary>Gets the configured tariff. Tesla Electric sites return an empty payload.</summary>
    Task<EnergyTariffRate> GetEnergyTariffRateAsync(long energySiteId, CancellationToken cancellationToken = default);

    /// <summary>Gets energy or backup calendar history.</summary>
    Task<EnergyCalendarHistoryResponse> GetEnergyCalendarHistoryAsync(long energySiteId, EnergyCalendarHistoryQuery query, CancellationToken cancellationToken = default);

    /// <summary>Gets Wall Connector charge telemetry history.</summary>
    Task<EnergyTelemetryHistoryResponse> GetEnergyTelemetryHistoryAsync(long energySiteId, EnergyTelemetryHistoryQuery query, CancellationToken cancellationToken = default);
}
