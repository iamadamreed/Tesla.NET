using Tesla.FleetApi.Models;

namespace Tesla.FleetApi;

/// <inheritdoc cref="FleetApiClient"/>
public sealed partial class FleetApiClient
{
    /// <inheritdoc />
    public async Task<ChargingHistoryPage> GetChargingHistoryAsync(ChargingHistoryQuery? query = null, CancellationToken cancellationToken = default)
    {
        string path = FleetApiQuery.Append(
            "/api/1/dx/charging/history",
            ("vin", query?.Vin),
            ("startTime", query?.StartTime),
            ("endTime", query?.EndTime),
            ("pageNo", FleetApiQuery.Format(query?.PageNo)),
            ("pageSize", FleetApiQuery.Format(query?.PageSize)),
            ("sortBy", query?.SortBy),
            ("sortOrder", query?.SortOrder));
        ChargingHistoryEnvelope envelope = await SendAsync(
            HttpMethod.Get,
            path,
            FleetApiJsonContext.Default.ChargingHistoryEnvelope,
            cancellationToken).ConfigureAwait(false);
        return NormalizeChargingHistory(envelope);
    }

    /// <inheritdoc />
    public Task<Stream> GetChargingInvoiceAsync(string invoiceId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(invoiceId);
        return SendStreamAsync(
            "/api/1/dx/charging/invoice/" + Uri.EscapeDataString(invoiceId),
            "application/pdf",
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ChargingSessionsResponse> GetChargingSessionsAsync(
        ChargingSessionsQuery? query = null,
        CancellationToken cancellationToken = default)
    {
        string path = FleetApiQuery.Append(
            "/api/1/dx/charging/sessions",
            ("vin", query?.Vin),
            ("date_from", query?.DateFrom),
            ("date_to", query?.DateTo),
            ("limit", FleetApiQuery.Format(query?.Limit)),
            ("offset", FleetApiQuery.Format(query?.Offset)));
        FleetApiEnvelope<ChargingSessionsResponse> envelope = await SendAsync(
            HttpMethod.Get,
            path,
            FleetApiJsonContext.Default.FleetApiEnvelopeChargingSessionsResponse,
            cancellationToken).ConfigureAwait(false);
        ChargingSessionsResponse response = envelope.Response ?? new ChargingSessionsResponse();
        if (response.Sessions is null && response.Data is not null)
        {
            response.Sessions = response.Data;
        }

        return response;
    }

    private static ChargingHistoryPage NormalizeChargingHistory(ChargingHistoryEnvelope envelope)
    {
        IReadOnlyList<ChargingHistoryEvent> events =
            envelope.Response?.Data ??
            envelope.Data ??
            [];
        int? total = envelope.Response?.TotalResults ?? envelope.TotalResults ?? envelope.Count;
        return new ChargingHistoryPage
        {
            Events = events,
            TotalResults = total,
        };
    }
}
