using Tesla.Telemetry.Server;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace Tesla.Telemetry.Server.Tests;

public sealed class FleetTelemetryStreamCodecTests
{
    private const string GoStreamHex =
        "1400000000000e001800140010000f00080004000e0000001400000040000000000000041400000018000000050000006d73672d31000000010000005600000006000000747869642d31000000000e001800100014000c00080004000e00000014000000280000003800000000f153653c0000001100000035594a3345314541304b463030303030310000000e00000076656869636c655f6465766963650000050000000a030102030000002000000076656869636c655f6465766963652e35594a3345314541304b4630303030303100000000";

    private const string GoAckHex =
        "1400000000000e001800140010000f00080004000e0000001400000030000000000000051400000018000000050000006d73672d31000000010000005600000006000000747869642d3100000000000000000000";

    [Test]
    public async Task EncodeStream_Matches_FleetTelemetry_Go_Bytes()
    {
        byte[] encoded = FleetTelemetryStreamCodec.EncodeStream(
            "txid-1"u8,
            "V",
            [0x0a, 0x03, 0x01, 0x02, 0x03],
            "vehicle_device.5YJ3E1EA0KF000001",
            "5YJ3E1EA0KF000001",
            1700000000,
            "msg-1"u8);

        await Assert.That(Convert.ToHexString(encoded).ToLowerInvariant()).IsEqualTo(GoStreamHex);
    }

    [Test]
    public async Task EncodeAck_Matches_FleetTelemetry_Go_Bytes()
    {
        byte[] encoded = FleetTelemetryStreamCodec.EncodeAck("txid-1"u8, "V", "msg-1"u8);
        await Assert.That(Convert.ToHexString(encoded).ToLowerInvariant()).IsEqualTo(GoAckHex);
    }

    [Test]
    public async Task Decode_Reads_Go_Stream_Frame()
    {
        FleetTelemetryStreamMessage message = FleetTelemetryStreamCodec.Decode(Convert.FromHexString(GoStreamHex));
        await Assert.That(System.Text.Encoding.UTF8.GetString(message.Txid)).IsEqualTo("txid-1");
        await Assert.That(message.Topic).IsEqualTo("V");
        await Assert.That(message.SenderId).IsEqualTo("vehicle_device.5YJ3E1EA0KF000001");
        await Assert.That(message.DeviceId).IsEqualTo("5YJ3E1EA0KF000001");
        await Assert.That(message.DeviceType).IsEqualTo("vehicle_device");
        await Assert.That(message.DeliveredAtEpochMs).IsEqualTo(0UL);
        await Assert.That(message.CreatedAt).IsEqualTo(1700000000u);
        await Assert.That(Convert.ToHexString(message.Payload).ToLowerInvariant()).IsEqualTo("0a03010203");
        await Assert.That(System.Text.Encoding.UTF8.GetString(message.MessageId)).IsEqualTo("msg-1");
    }

    [Test]
    public async Task Decode_Reads_Go_Frame_With_Empty_Payload_Vin_And_DeviceId()
    {
        FleetTelemetryStreamMessage message = FleetTelemetryStreamCodec.Decode(Convert.FromHexString(TeslaGoFrames.EmptyPayloadVin));
        await Assert.That(message.Topic).IsEqualTo("V");
        await Assert.That(message.DeviceType).IsEqualTo("vehicle_device");
        await Assert.That(message.DeviceId).IsEqualTo("5YJ3E1EA0KF000001");
        await Assert.That(message.SenderId).IsEqualTo("vehicle_device.5YJ3E1EA0KF000001");
        await Assert.That(Convert.ToHexString(message.Payload).ToLowerInvariant()).IsEqualTo(TeslaGoFrames.VehicleDataPayload);
        await Assert.That(string.IsNullOrEmpty(Tesla.Telemetry.FleetTelemetryRecordParser.ParseProtobuf(
            Tesla.Telemetry.FleetTelemetryRecordKind.VehicleData,
            message.Payload).Vin)).IsTrue();
    }

    [Test]
    public async Task Decode_Reads_Go_DeliveredAtEpochMs()
    {
        FleetTelemetryStreamMessage message = FleetTelemetryStreamCodec.Decode(Convert.FromHexString(TeslaGoFrames.DeliveredAt));
        await Assert.That(message.DeviceId).IsEqualTo("5YJ3E1EA0KF000001");
        await Assert.That(message.DeliveredAtEpochMs).IsEqualTo(1700000000123UL);
    }

    [Test]
    public async Task EncodeAck_Without_MessageId_Matches_FleetTelemetry_Serializer()
    {
        byte[] encoded = FleetTelemetryStreamCodec.EncodeAck("txid-1"u8, "V", []);
        await Assert.That(Convert.ToHexString(encoded).ToLowerInvariant()).IsEqualTo(TeslaGoFrames.AckNoMessageId);
    }

    [Test]
    public async Task EncodeStream_With_DeliveredAt_Matches_Go_Bytes()
    {
        byte[] encoded = FleetTelemetryStreamCodec.EncodeStream(
            "txid-1"u8,
            "V",
            Convert.FromHexString(TeslaGoFrames.VehicleDataPayload),
            "vehicle_device.5YJ3E1EA0KF000001",
            "5YJ3E1EA0KF000001",
            1700000000,
            "msg-1"u8,
            1700000000123UL);
        await Assert.That(Convert.ToHexString(encoded).ToLowerInvariant()).IsEqualTo(TeslaGoFrames.DeliveredAt);
    }
}
