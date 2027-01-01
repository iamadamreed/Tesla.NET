using System.Text.Json;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using Tesla.Telemetry;
using Tesla.Telemetry.Server;
using Telemetry.VehicleData;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;
using Field = Telemetry.VehicleData.Field;
using Value = Telemetry.VehicleData.Value;

namespace Tesla.Telemetry.Server.Tests;

public sealed class JsonLinesStructuredValueTests
{
    [Test]
    public async Task JsonLines_Keeps_Location_Structured_And_Odometer_Precision()
    {
        Payload payload = CreateSyntheticPayload();

        byte[] frame = FleetTelemetryStreamCodec.EncodeStream(
            "txid-synth"u8,
            "V",
            payload.ToByteArray(),
            "vehicle_device.5YJ3E1EA0KF000001",
            "5YJ3E1EA0KF000001",
            1_798_819_200,
            []);

        FleetTelemetryStreamMessage message = FleetTelemetryStreamCodec.Decode(frame);
        FleetTelemetryRecord parsed = FleetTelemetryRecordParser.ParseProtobuf(FleetTelemetryRecordKind.VehicleData, message.Payload);
        Dictionary<string, object?> fields = new(StringComparer.Ordinal);
        foreach (Datum datum in parsed.VehicleData!.Data)
        {
            fields[FleetTelemetryFieldNames.GetOfficialName(datum.Key)] =
                FleetTelemetryValueConverter.ToSinkValue(FleetTelemetryValueConverter.Decode(datum.Key, datum.Value));
        }

        JsonLinesRecord line = JsonLinesRecord.From(new TelemetrySinkRecord
        {
            Vin = "5YJ3E1EA0KF000001",
            CreatedAt = parsed.VehicleData.CreatedAt?.ToDateTimeOffset(),
            Kind = "VehicleData",
            Fields = fields,
        });

        string json = JsonSerializer.Serialize(line, TelemetryServerJsonContext.Default.JsonLinesRecord);
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement location = document.RootElement.GetProperty("fields").GetProperty("Location");
        await Assert.That(location.ValueKind).IsEqualTo(JsonValueKind.Object);
        await Assert.That(location.GetProperty("latitude").GetDouble()).IsEqualTo(37.0);
        await Assert.That(location.GetProperty("longitude").GetDouble()).IsEqualTo(-122.0);
        await Assert.That(document.RootElement.GetProperty("fields").GetProperty("Odometer").GetDouble()).IsEqualTo(12345.678901234567);
        await Assert.That(document.RootElement.GetProperty("fields").GetProperty("VehicleSpeed").GetDouble()).IsEqualTo(12.5);
        await Assert.That(parsed.VehicleData.Data[0].Value.ValueCase).IsEqualTo(Value.ValueOneofCase.LocationValue);
        await Assert.That(parsed.VehicleData.Data[1].Value.ValueCase).IsEqualTo(Value.ValueOneofCase.DoubleValue);
        await Assert.That(string.IsNullOrEmpty(parsed.Vin)).IsTrue();
        await Assert.That(message.DeviceId).IsEqualTo("5YJ3E1EA0KF000001");
    }

    private static Payload CreateSyntheticPayload() => new()
    {
        CreatedAt = Timestamp.FromDateTime(DateTime.SpecifyKind(new DateTime(2027, 1, 1, 0, 0, 0), DateTimeKind.Utc)),
        Data =
        {
            new Datum
            {
                Key = Field.Location,
                Value = new Value { LocationValue = new LocationValue { Latitude = 37.0, Longitude = -122.0 } },
            },
            new Datum
            {
                Key = Field.Odometer,
                Value = new Value { DoubleValue = 12345.678901234567 },
            },
            new Datum
            {
                Key = Field.VehicleSpeed,
                Value = new Value { DoubleValue = 12.5 },
            },
        },
    };
}
