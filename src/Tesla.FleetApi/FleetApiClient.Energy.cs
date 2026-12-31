using System.Globalization;
using Tesla.FleetApi.Models;

namespace Tesla.FleetApi;

/// <inheritdoc cref="FleetApiClient"/>
public sealed partial class FleetApiClient
{
    /// <inheritdoc />
    public Task<IReadOnlyList<EnergyProduct>> GetProductsAsync(CancellationToken cancellationToken = default) =>
        GetListAsync("/api/1/products", FleetApiJsonContext.Default.FleetApiEnvelopeListEnergyProduct, cancellationToken);

    /// <inheritdoc />
    public Task<EnergySiteInfo> GetEnergySiteInfoAsync(long energySiteId, CancellationToken cancellationToken = default) =>
        GetResponseAsync(EnergyPath(energySiteId, "site_info"), FleetApiJsonContext.Default.FleetApiEnvelopeEnergySiteInfo, cancellationToken);

    /// <inheritdoc />
    public Task<EnergyLiveStatus> GetEnergyLiveStatusAsync(long energySiteId, CancellationToken cancellationToken = default) =>
        GetResponseAsync(EnergyPath(energySiteId, "live_status"), FleetApiJsonContext.Default.FleetApiEnvelopeEnergyLiveStatus, cancellationToken);

    /// <inheritdoc />
    public Task<EnergySiteStatus> GetEnergySiteStatusAsync(long energySiteId, CancellationToken cancellationToken = default) =>
        GetResponseAsync(EnergyPath(energySiteId, "site_status"), FleetApiJsonContext.Default.FleetApiEnvelopeEnergySiteStatus, cancellationToken);

    /// <inheritdoc />
    public Task<EnergyBackupTimeRemaining> GetEnergyBackupTimeRemainingAsync(long energySiteId, CancellationToken cancellationToken = default) =>
        GetResponseAsync(
            EnergyPath(energySiteId, "backup_time_remaining"),
            FleetApiJsonContext.Default.FleetApiEnvelopeEnergyBackupTimeRemaining,
            cancellationToken);

    /// <inheritdoc />
    public Task<EnergyChargerLiveStatus> GetEnergyChargerLiveStatusAsync(long energySiteId, CancellationToken cancellationToken = default) =>
        GetResponseAsync(
            EnergyPath(energySiteId, "charger_live_status"),
            FleetApiJsonContext.Default.FleetApiEnvelopeEnergyChargerLiveStatus,
            cancellationToken);

    /// <inheritdoc />
    public Task<EnergyTariffRate> GetEnergyTariffRateAsync(long energySiteId, CancellationToken cancellationToken = default) =>
        GetResponseAsync(EnergyPath(energySiteId, "tariff_rate"), FleetApiJsonContext.Default.FleetApiEnvelopeEnergyTariffRate, cancellationToken);

    /// <inheritdoc />
    public Task<EnergyCalendarHistoryResponse> GetEnergyCalendarHistoryAsync(
        long energySiteId,
        EnergyCalendarHistoryQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentException.ThrowIfNullOrWhiteSpace(query.Kind, nameof(query));
        string path = FleetApiQuery.Append(
            EnergyPath(energySiteId, "calendar_history"),
            ("kind", query.Kind),
            ("start_date", query.StartDate),
            ("end_date", query.EndDate),
            ("period", query.Period),
            ("time_zone", query.TimeZone));
        return GetResponseAsync(path, FleetApiJsonContext.Default.FleetApiEnvelopeEnergyCalendarHistoryResponse, cancellationToken);
    }

    /// <inheritdoc />
    public Task<EnergyTelemetryHistoryResponse> GetEnergyTelemetryHistoryAsync(
        long energySiteId,
        EnergyTelemetryHistoryQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentException.ThrowIfNullOrWhiteSpace(query.Kind, nameof(query));
        string path = FleetApiQuery.Append(
            EnergyPath(energySiteId, "telemetry_history"),
            ("kind", query.Kind),
            ("start_date", query.StartDate),
            ("end_date", query.EndDate),
            ("time_zone", query.TimeZone));
        return GetResponseAsync(path, FleetApiJsonContext.Default.FleetApiEnvelopeEnergyTelemetryHistoryResponse, cancellationToken);
    }

    private static string EnergyPath(long energySiteId, string leaf) =>
        "/api/1/energy_sites/" + energySiteId.ToString(CultureInfo.InvariantCulture) + "/" + leaf;
}
