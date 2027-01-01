using Google.Protobuf.WellKnownTypes;
using Tesla.Telemetry;
using Telemetry.VehicleAlerts;
using Telemetry.VehicleConnectivity;
using Telemetry.VehicleData;
using Telemetry.VehicleError;
using Telemetry.VehicleMetrics;

namespace Tesla.Telemetry.Server;

internal static class TelemetryRecordFactory
{
    public static TelemetrySinkRecord FromParsed(FleetTelemetryRecord parsed, string vin, IReadOnlyList<string> anomalies)
    {
        Dictionary<string, object?> fields = new(StringComparer.Ordinal);
        DateTimeOffset? createdAt = null;
        switch (parsed.Kind)
        {
            case FleetTelemetryRecordKind.VehicleData when parsed.VehicleData is not null:
                createdAt = ToOffset(parsed.VehicleData.CreatedAt);
                foreach (Datum datum in parsed.VehicleData.Data)
                {
                    fields[FleetTelemetryFieldNames.GetOfficialName(datum.Key)] = FleetTelemetryValueConverter.ToSinkValue(
                        FleetTelemetryValueConverter.Decode(datum.Key, datum.Value));
                }

                break;
            case FleetTelemetryRecordKind.Alerts when parsed.Alerts is not null:
                createdAt = ToOffset(parsed.Alerts.CreatedAt);
                fields["alerts"] = parsed.Alerts.Alerts.Select(static alert => new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["name"] = alert.Name,
                    ["audiences"] = alert.Audiences.Select(static audience => audience.ToString()).ToArray(),
                    ["started_at"] = ToOffset(alert.StartedAt),
                    ["ended_at"] = ToOffset(alert.EndedAt),
                }).ToArray();
                break;
            case FleetTelemetryRecordKind.Errors when parsed.Errors is not null:
                createdAt = ToOffset(parsed.Errors.CreatedAt);
                fields["errors"] = parsed.Errors.Errors.Select(static error => new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["name"] = error.Name,
                    ["body"] = error.Body,
                    ["created_at"] = ToOffset(error.CreatedAt),
                    ["tags"] = error.Tags.ToDictionary(static pair => pair.Key, static pair => pair.Value, StringComparer.Ordinal),
                }).ToArray();
                break;
            case FleetTelemetryRecordKind.Connectivity when parsed.Connectivity is not null:
                createdAt = ToOffset(parsed.Connectivity.CreatedAt);
                fields["status"] = parsed.Connectivity.Status.ToString();
                fields["connection_id"] = parsed.Connectivity.ConnectionId;
                fields["network_interface"] = parsed.Connectivity.NetworkInterface;
                break;
            case FleetTelemetryRecordKind.Metrics when parsed.Metrics is not null:
                createdAt = ToOffset(parsed.Metrics.CreatedAt);
                fields["metrics"] = parsed.Metrics.Metrics.Select(static metric => new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["name"] = metric.Name,
                    ["value"] = metric.Value,
                    ["tags"] = metric.Tags.ToDictionary(static pair => pair.Key, static pair => pair.Value, StringComparer.Ordinal),
                }).ToArray();
                break;
        }

        return new TelemetrySinkRecord
        {
            Vin = vin,
            CreatedAt = createdAt,
            Kind = parsed.Kind.ToString(),
            Fields = fields,
            Anomalies = anomalies,
        };
    }

    public static string? ReadPayloadVin(FleetTelemetryRecord parsed) => parsed.Vin;

    private static DateTimeOffset? ToOffset(Timestamp? timestamp) =>
        timestamp is null ? null : timestamp.ToDateTimeOffset();
}
