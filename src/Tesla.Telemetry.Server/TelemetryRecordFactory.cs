using Google.Protobuf.WellKnownTypes;
using Tesla.Telemetry;
using Telemetry.VehicleAlerts;
using Telemetry.VehicleConnectivity;
using Telemetry.VehicleData;
using Telemetry.VehicleError;
using Telemetry.VehicleMetrics;
using VehicleDataValue = Telemetry.VehicleData.Value;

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
                    fields[datum.Key.ToString()] = ConvertValue(datum.Value);
                }

                break;
            case FleetTelemetryRecordKind.Alerts when parsed.Alerts is not null:
                createdAt = ToOffset(parsed.Alerts.CreatedAt);
                fields["alerts"] = parsed.Alerts.Alerts.Select(static a => a.Name).ToArray();
                break;
            case FleetTelemetryRecordKind.Errors when parsed.Errors is not null:
                createdAt = ToOffset(parsed.Errors.CreatedAt);
                fields["errors"] = parsed.Errors.Errors.Select(static e => e.Name).ToArray();
                break;
            case FleetTelemetryRecordKind.Connectivity when parsed.Connectivity is not null:
                createdAt = ToOffset(parsed.Connectivity.CreatedAt);
                fields["status"] = parsed.Connectivity.Status.ToString();
                break;
            case FleetTelemetryRecordKind.Metrics when parsed.Metrics is not null:
                createdAt = ToOffset(parsed.Metrics.CreatedAt);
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

    private static object? ConvertValue(VehicleDataValue? value)
    {
        if (value is null)
        {
            return null;
        }

        return value.ValueCase switch
        {
            VehicleDataValue.ValueOneofCase.StringValue => value.StringValue,
            VehicleDataValue.ValueOneofCase.IntValue => value.IntValue,
            VehicleDataValue.ValueOneofCase.LongValue => value.LongValue,
            VehicleDataValue.ValueOneofCase.FloatValue => value.FloatValue,
            VehicleDataValue.ValueOneofCase.DoubleValue => value.DoubleValue,
            VehicleDataValue.ValueOneofCase.BooleanValue => value.BooleanValue,
            VehicleDataValue.ValueOneofCase.LocationValue => new Dictionary<string, double>(StringComparer.Ordinal)
            {
                ["latitude"] = value.LocationValue.Latitude,
                ["longitude"] = value.LocationValue.Longitude,
            },
            VehicleDataValue.ValueOneofCase.Invalid => null,
            _ => value.ToString(),
        };
    }
}
