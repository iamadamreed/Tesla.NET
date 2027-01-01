using Tesla.Telemetry.Server;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace Tesla.Telemetry.Server.Tests;

public sealed class TelemetryVinResolverTests
{
    [Test]
    public async Task ReadEnvelopeVin_Prefers_DeviceId()
    {
        FleetTelemetryStreamMessage message = new()
        {
            Txid = "txid-1"u8.ToArray(),
            Topic = "V",
            Payload = [],
            DeviceId = CertificateFactory.SampleVin,
            SenderId = "vehicle_device.OTHERVIN000000001",
        };

        await Assert.That(TelemetryVinResolver.ReadEnvelopeVin(message)).IsEqualTo(CertificateFactory.SampleVin);
    }

    [Test]
    public async Task ReadEnvelopeVin_Falls_Back_To_SenderId()
    {
        FleetTelemetryStreamMessage message = new()
        {
            Txid = "txid-1"u8.ToArray(),
            Topic = "V",
            Payload = [],
            SenderId = "vehicle_device." + CertificateFactory.SampleVin,
        };

        await Assert.That(TelemetryVinResolver.ReadEnvelopeVin(message)).IsEqualTo(CertificateFactory.SampleVin);
    }

    [Test]
    public async Task NormalizePayloadVin_Treats_Empty_String_As_Missing()
    {
        await Assert.That(TelemetryVinResolver.NormalizePayloadVin(string.Empty)).IsNull();
        await Assert.That(TelemetryVinResolver.NormalizePayloadVin("   ")).IsNull();
    }
}
