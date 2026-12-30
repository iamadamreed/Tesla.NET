using Google.Protobuf;
using Tesla.Abstractions.Errors;
using Telemetry.VehicleAlerts;
using Telemetry.VehicleConnectivity;
using Telemetry.VehicleData;
using Telemetry.VehicleError;
using Telemetry.VehicleMetrics;

namespace Tesla.Telemetry;

/// <summary>
/// Parses Fleet Telemetry server output records in protobuf binary or proto JSON form.
/// </summary>
/// <remarks>
/// The official fleet-telemetry server stores protobuf payloads by default and can emit proto JSON when
/// <c>transmit_decoded_records</c> is enabled. Kafka/ZMQ producers publish the protobuf (or decoded JSON) payload.
/// </remarks>
public static class FleetTelemetryRecordParser
{
    private static readonly JsonParser JsonParser = new(JsonParser.Settings.Default.WithIgnoreUnknownFields(true));

    /// <summary>
    /// Parses a protobuf-encoded record.
    /// </summary>
    /// <param name="kind">The record topic.</param>
    /// <param name="payload">The protobuf bytes.</param>
    /// <returns>The parsed record.</returns>
    public static FleetTelemetryRecord ParseProtobuf(FleetTelemetryRecordKind kind, ReadOnlySpan<byte> payload)
    {
        byte[] bytes = payload.ToArray();
        return kind switch
        {
            FleetTelemetryRecordKind.VehicleData => FromPayload(Payload.Parser.ParseFrom(bytes)),
            FleetTelemetryRecordKind.Alerts => FromAlerts(VehicleAlerts.Parser.ParseFrom(bytes)),
            FleetTelemetryRecordKind.Errors => FromErrors(VehicleErrors.Parser.ParseFrom(bytes)),
            FleetTelemetryRecordKind.Connectivity => FromConnectivity(VehicleConnectivity.Parser.ParseFrom(bytes)),
            FleetTelemetryRecordKind.Metrics => FromMetrics(VehicleMetrics.Parser.ParseFrom(bytes)),
            _ => throw new TeslaException(TeslaErrorCode.InvalidRequest, false, $"Unsupported telemetry record kind '{kind}'."),
        };
    }

    /// <summary>
    /// Parses a proto JSON record as emitted by fleet-telemetry when decoded records are enabled.
    /// </summary>
    /// <param name="kind">The record topic.</param>
    /// <param name="json">The proto JSON payload.</param>
    /// <returns>The parsed record.</returns>
    public static FleetTelemetryRecord ParseJson(FleetTelemetryRecordKind kind, string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        return kind switch
        {
            FleetTelemetryRecordKind.VehicleData => FromPayload(JsonParser.Parse<Payload>(json)),
            FleetTelemetryRecordKind.Alerts => FromAlerts(JsonParser.Parse<VehicleAlerts>(json)),
            FleetTelemetryRecordKind.Errors => FromErrors(JsonParser.Parse<VehicleErrors>(json)),
            FleetTelemetryRecordKind.Connectivity => FromConnectivity(JsonParser.Parse<VehicleConnectivity>(json)),
            FleetTelemetryRecordKind.Metrics => FromMetrics(JsonParser.Parse<VehicleMetrics>(json)),
            _ => throw new TeslaException(TeslaErrorCode.InvalidRequest, false, $"Unsupported telemetry record kind '{kind}'."),
        };
    }

    /// <summary>
    /// Maps a fleet-telemetry topic string onto <see cref="FleetTelemetryRecordKind"/>.
    /// </summary>
    /// <param name="topic">The fleet-telemetry topic, for example <c>V</c> or <c>alerts</c>.</param>
    /// <returns>The matching record kind.</returns>
    public static FleetTelemetryRecordKind ParseTopic(string topic)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(topic);
        return topic switch
        {
            "V" or "vehicle_data" => FleetTelemetryRecordKind.VehicleData,
            "alerts" => FleetTelemetryRecordKind.Alerts,
            "errors" => FleetTelemetryRecordKind.Errors,
            "connectivity" => FleetTelemetryRecordKind.Connectivity,
            "metrics" => FleetTelemetryRecordKind.Metrics,
            _ => FleetTelemetryRecordKind.Unknown,
        };
    }

    /// <summary>
    /// Parses either protobuf or JSON. JSON is detected by a leading <c>{</c> or <c>[</c>.
    /// </summary>
    /// <param name="kind">The record topic.</param>
    /// <param name="payload">The raw payload bytes.</param>
    /// <returns>The parsed record.</returns>
    public static FleetTelemetryRecord Parse(FleetTelemetryRecordKind kind, ReadOnlySpan<byte> payload)
    {
        if (payload.Length > 0 && (payload[0] == (byte)'{' || payload[0] == (byte)'['))
        {
            return ParseJson(kind, System.Text.Encoding.UTF8.GetString(payload));
        }

        return ParseProtobuf(kind, payload);
    }

    private static FleetTelemetryRecord FromPayload(Payload payload) => new()
    {
        Kind = FleetTelemetryRecordKind.VehicleData,
        Vin = payload.Vin,
        VehicleData = payload,
    };

    private static FleetTelemetryRecord FromAlerts(VehicleAlerts alerts) => new()
    {
        Kind = FleetTelemetryRecordKind.Alerts,
        Vin = alerts.Vin,
        Alerts = alerts,
    };

    private static FleetTelemetryRecord FromErrors(VehicleErrors errors) => new()
    {
        Kind = FleetTelemetryRecordKind.Errors,
        Vin = errors.Vin,
        Errors = errors,
    };

    private static FleetTelemetryRecord FromConnectivity(VehicleConnectivity connectivity) => new()
    {
        Kind = FleetTelemetryRecordKind.Connectivity,
        Vin = connectivity.Vin,
        Connectivity = connectivity,
    };

    private static FleetTelemetryRecord FromMetrics(VehicleMetrics metrics) => new()
    {
        Kind = FleetTelemetryRecordKind.Metrics,
        Vin = metrics.Vin,
        Metrics = metrics,
    };
}
