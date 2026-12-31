using Tesla.Abstractions.Identifiers;
using Tesla.FleetApi.Models;

namespace Tesla.FleetApi;

/// <inheritdoc cref="FleetApiClient"/>
public sealed partial class FleetApiClient
{
    /// <inheritdoc />
    public Task<VehicleSummary> GetVehicleAsync(Vin vin, CancellationToken cancellationToken = default) =>
        GetResponseAsync($"/api/1/vehicles/{vin.Value}", FleetApiJsonContext.Default.FleetApiEnvelopeVehicleSummary, cancellationToken);

    /// <inheritdoc />
    public Task<VehicleDataResponse> GetVehicleDataAsync(Vin vin, VehicleDataQuery? query = null, CancellationToken cancellationToken = default)
    {
        string path = $"/api/1/vehicles/{vin.Value}/vehicle_data";
        if (query?.Endpoints is { Count: > 0 } endpoints)
        {
            path = FleetApiQuery.Append(path, ("endpoints", string.Join(';', endpoints)));
        }

        return GetResponseAsync(path, FleetApiJsonContext.Default.FleetApiEnvelopeVehicleDataResponse, cancellationToken);
    }

    /// <inheritdoc />
    public Task<VehicleDataResponse> GetVehicleDataCachedAsync(Vin vin, CancellationToken cancellationToken = default) =>
        GetResponseAsync(
            $"/api/1/vehicles/{vin.Value}/vehicle_data_cached",
            FleetApiJsonContext.Default.FleetApiEnvelopeVehicleDataResponse,
            cancellationToken);

    /// <inheritdoc />
    public Task<bool> GetMobileEnabledAsync(Vin vin, CancellationToken cancellationToken = default) =>
        GetBoolAsync($"/api/1/vehicles/{vin.Value}/mobile_enabled", cancellationToken);

    /// <inheritdoc />
    public Task<NearbyChargingSitesResponse> GetNearbyChargingSitesAsync(
        Vin vin,
        NearbyChargingSitesQuery? query = null,
        CancellationToken cancellationToken = default)
    {
        string path = FleetApiQuery.Append(
            $"/api/1/vehicles/{vin.Value}/nearby_charging_sites",
            ("count", FleetApiQuery.Format(query?.Count)),
            ("radius", FleetApiQuery.Format(query?.Radius)),
            ("detail", FleetApiQuery.Format(query?.Detail)));
        return GetResponseAsync(path, FleetApiJsonContext.Default.FleetApiEnvelopeNearbyChargingSitesResponse, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ReleaseNotesResponse> GetReleaseNotesAsync(
        Vin vin,
        ReleaseNotesQuery? query = null,
        CancellationToken cancellationToken = default)
    {
        string path = FleetApiQuery.Append(
            $"/api/1/vehicles/{vin.Value}/release_notes",
            ("staged", FleetApiQuery.Format(query?.Staged)),
            ("language", query?.Language));
        return GetResponseAsync(path, FleetApiJsonContext.Default.FleetApiEnvelopeReleaseNotesResponse, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ServiceDataResponse> GetServiceDataAsync(Vin vin, CancellationToken cancellationToken = default) =>
        GetResponseAsync($"/api/1/vehicles/{vin.Value}/service_data", FleetApiJsonContext.Default.FleetApiEnvelopeServiceDataResponse, cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<VehicleDriver>> GetDriversAsync(Vin vin, CancellationToken cancellationToken = default) =>
        GetListAsync($"/api/1/vehicles/{vin.Value}/drivers", FleetApiJsonContext.Default.FleetApiEnvelopeListVehicleDriver, cancellationToken);

    /// <inheritdoc />
    public async Task<FleetStatusResponse> GetFleetStatusAsync(IReadOnlyList<string> vins, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(vins);
        FleetApiEnvelope<FleetStatusResponse> envelope = await SendAsync(
            HttpMethod.Post,
            "/api/1/vehicles/fleet_status",
            new FleetStatusRequest { Vins = vins },
            FleetApiJsonContext.Default.FleetStatusRequest,
            FleetApiJsonContext.Default.FleetApiEnvelopeFleetStatusResponse,
            cancellationToken).ConfigureAwait(false);
        return envelope.Response ?? new FleetStatusResponse();
    }

    /// <inheritdoc />
    public Task<RecentAlertsResponse> GetRecentAlertsAsync(Vin vin, CancellationToken cancellationToken = default) =>
        GetResponseAsync($"/api/1/vehicles/{vin.Value}/recent_alerts", FleetApiJsonContext.Default.FleetApiEnvelopeRecentAlertsResponse, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceHistoryResponse> GetServiceHistoryAsync(
        Vin vin,
        ServiceHistoryQuery? query = null,
        CancellationToken cancellationToken = default)
    {
        string path = FleetApiQuery.Append(
            $"/api/1/vehicles/{vin.Value}/service_history",
            ("page", FleetApiQuery.Format(query?.Page)),
            ("per_page", FleetApiQuery.Format(query?.PerPage)));
        return GetResponseAsync(path, FleetApiJsonContext.Default.FleetApiEnvelopeServiceHistoryResponse, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ServiceVisitDetail> GetServiceHistoryVisitAsync(Vin vin, string serviceVisitId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceVisitId);
        return GetResponseAsync(
            $"/api/1/vehicles/{vin.Value}/service_history/{Uri.EscapeDataString(serviceVisitId)}",
            FleetApiJsonContext.Default.FleetApiEnvelopeServiceVisitDetail,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<InvitationsResponse> GetInvitationsAsync(
        Vin vin,
        InvitationsQuery? query = null,
        CancellationToken cancellationToken = default)
    {
        string path = FleetApiQuery.Append(
            $"/api/1/vehicles/{vin.Value}/invitations",
            ("page", FleetApiQuery.Format(query?.Page)),
            ("per_page", FleetApiQuery.Format(query?.PerPage)));
        return GetResponseAsync(path, FleetApiJsonContext.Default.FleetApiEnvelopeInvitationsResponse, cancellationToken);
    }

    /// <inheritdoc />
    public Task<DataReportListResponse> GetDataReportsAsync(Vin vin, CancellationToken cancellationToken = default) =>
        GetResponseAsync($"/api/1/vehicles/{vin.Value}/data_report", FleetApiJsonContext.Default.FleetApiEnvelopeDataReportListResponse, cancellationToken);

    /// <inheritdoc />
    public Task<VehicleSpecsResponse> GetVehicleSpecsAsync(Vin vin, CancellationToken cancellationToken = default) =>
        GetResponseAsync($"/api/1/vehicles/{vin.Value}/specs", FleetApiJsonContext.Default.FleetApiEnvelopeVehicleSpecsResponse, cancellationToken);

    /// <inheritdoc />
    public Task<VehicleOptionsResponse> GetVehicleOptionsAsync(Vin vin, CancellationToken cancellationToken = default) =>
        GetResponseAsync(
            FleetApiQuery.Append("/api/1/dx/vehicles/options", ("vin", vin.Value)),
            FleetApiJsonContext.Default.FleetApiEnvelopeVehicleOptionsResponse,
            cancellationToken);

    /// <inheritdoc />
    public Task<WarrantyDetailsResponse> GetWarrantyDetailsAsync(Vin vin, CancellationToken cancellationToken = default) =>
        GetResponseAsync(
            FleetApiQuery.Append("/api/1/dx/warranty/details", ("vin", vin.Value)),
            FleetApiJsonContext.Default.FleetApiEnvelopeWarrantyDetailsResponse,
            cancellationToken);

    /// <inheritdoc />
    public Task<EligibleSubscriptionsResponse> GetEligibleSubscriptionsAsync(Vin vin, CancellationToken cancellationToken = default) =>
        GetResponseAsync(
            FleetApiQuery.Append("/api/1/dx/vehicles/subscriptions/eligibility", ("vin", vin.Value)),
            FleetApiJsonContext.Default.FleetApiEnvelopeEligibleSubscriptionsResponse,
            cancellationToken);

    /// <inheritdoc />
    public Task<EligibleUpgradesResponse> GetEligibleUpgradesAsync(Vin vin, CancellationToken cancellationToken = default) =>
        GetResponseAsync(
            FleetApiQuery.Append("/api/1/dx/vehicles/upgrades/eligibility", ("vin", vin.Value)),
            FleetApiJsonContext.Default.FleetApiEnvelopeEligibleUpgradesResponse,
            cancellationToken);

    /// <inheritdoc />
    public Task<EnterpriseRolesResponse> GetEnterpriseRolesAsync(Vin vin, CancellationToken cancellationToken = default) =>
        GetResponseAsync(
            $"/api/1/dx/enterprise/v1/{vin.Value}/roles",
            FleetApiJsonContext.Default.FleetApiEnvelopeEnterpriseRolesResponse,
            cancellationToken);
}
