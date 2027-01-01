using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using Tesla.Telemetry;
using Telemetry.VehicleData;
using Field = Telemetry.VehicleData.Field;
using Value = Telemetry.VehicleData.Value;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace Tesla.Telemetry.Tests;

public sealed class TelemetryTests
{
    [Test]
    public async Task Builder_Requires_Host_Ca_And_Fields()
    {
        FleetTelemetryConfigBuilder builder = new();
        await Assert.That(() => builder.Build()).Throws<Tesla.Abstractions.Errors.TeslaException>();

        FleetTelemetryConfig config = new FleetTelemetryConfigBuilder()
            .WithHostname("telemetry.example.com")
            .WithCertificateAuthority("-----BEGIN CERTIFICATE-----\nMIIB\n-----END CERTIFICATE-----")
            .WithDeliveryPolicy("latest")
            .WithPreferTyped(true)
            .AddField(Field.Soc, new FleetTelemetryFieldOptions { IntervalSeconds = 60, MinimumDelta = 0.5 })
            .AddField("VehicleSpeed", new FleetTelemetryFieldOptions { IntervalSeconds = 10, IncludeFields = ["Gear"] })
            .Build();

        await Assert.That(config.Fields.ContainsKey("Soc")).IsTrue();
        await Assert.That(config.Fields["VehicleSpeed"].IncludeFields).Contains("Gear");
        await Assert.That(FleetTelemetryConfigBuilder.RequiresLocationScope("Location")).IsTrue();
        await Assert.That(FleetTelemetryConfigBuilder.RequiresLocationScope("GpsAccuracyMeters")).IsTrue();
    }

    [Test]
    public async Task Builder_Rejects_Invalid_Include_Fields_And_SelfDriving_Delta()
    {
        FleetTelemetryConfigBuilder missingDelta = new FleetTelemetryConfigBuilder()
            .WithHostname("telemetry.example.com")
            .WithCertificateAuthority("ca");
        await Assert.That(() => missingDelta.AddField(Field.SelfDrivingMilesSinceReset, 60)).Throws<Tesla.Abstractions.Errors.TeslaException>();

        FleetTelemetryConfigBuilder badInclude = new FleetTelemetryConfigBuilder()
            .WithHostname("telemetry.example.com")
            .WithCertificateAuthority("ca");
        await Assert.That(() => badInclude.AddField(Field.VehicleSpeed, new FleetTelemetryFieldOptions { IntervalSeconds = 10, IncludeFields = ["MilesSinceReset"] })).Throws<Tesla.Abstractions.Errors.TeslaException>();
    }

    [Test]
    public async Task Parser_Reads_Protobuf_And_Json_Payloads()
    {
        Payload payload = new()
        {
            Vin = "5YJ3E1EA0KF000001",
            CreatedAt = Timestamp.FromDateTime(DateTime.SpecifyKind(new DateTime(2026, 12, 30, 0, 0, 0), DateTimeKind.Utc)),
            Data =
            {
                new Datum
                {
                    Key = Field.Soc,
                    Value = new Value { DoubleValue = 81.5 },
                },
            },
        };

        byte[] protobuf = payload.ToByteArray();
        FleetTelemetryRecord protoRecord = FleetTelemetryRecordParser.ParseProtobuf(FleetTelemetryRecordKind.VehicleData, protobuf);
        await Assert.That(protoRecord.Vin).IsEqualTo("5YJ3E1EA0KF000001");
        await Assert.That(protoRecord.VehicleData!.Data[0].Value.DoubleValue).IsEqualTo(81.5);

        string json = JsonFormatter.Default.Format(payload);
        FleetTelemetryRecord jsonRecord = FleetTelemetryRecordParser.ParseJson(FleetTelemetryRecordKind.VehicleData, json);
        await Assert.That(jsonRecord.VehicleData!.Data[0].Key).IsEqualTo(Field.Soc);

        FleetTelemetryRecord auto = FleetTelemetryRecordParser.Parse(FleetTelemetryRecordKind.VehicleData, protobuf);
        await Assert.That(auto.Kind).IsEqualTo(FleetTelemetryRecordKind.VehicleData);
        await Assert.That(FleetTelemetryRecordParser.ParseTopic("V")).IsEqualTo(FleetTelemetryRecordKind.VehicleData);
    }
}
