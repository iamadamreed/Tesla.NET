using Tesla.Telemetry;
using Tesla.Telemetry.Crypto;
using Telemetry.VehicleData;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace Tesla.Telemetry.Tests;

public sealed class SchnorrAndJwsTests
{
    [Test]
    public async Task Rfc6979_Matches_VehicleCommand_Sample_Vector()
    {
        byte[] scalar =
        [
            0xc9, 0xaf, 0xa9, 0xd8, 0x45, 0xba, 0x75, 0x16, 0x6b, 0x5c, 0x21, 0x57,
            0x67, 0xb1, 0xd6, 0x93, 0x4e, 0x50, 0xc3, 0xdb, 0x36, 0xe8, 0x9b, 0x12,
            0x7b, 0x8a, 0x62, 0x2b, 0x12, 0x0f, 0x67, 0x21,
        ];
        byte[] expected =
        [
            0xa6, 0xe3, 0xc5, 0x7d, 0xd0, 0x1a, 0xbe, 0x90, 0x08, 0x65, 0x38, 0x39,
            0x83, 0x55, 0xdd, 0x4c, 0x3b, 0x17, 0xaa, 0x87, 0x33, 0x82, 0xb0, 0xf2,
            0x4d, 0x61, 0x29, 0x49, 0x3d, 0x8a, 0xad, 0x60,
        ];
        byte[] digest = System.Security.Cryptography.SHA256.HashData("sample"u8);
        byte[] nonce = Rfc6979.DeterministicNonce(scalar, digest);
        await Assert.That(Convert.ToHexString(nonce)).IsEqualTo(Convert.ToHexString(expected));
    }

    [Test]
    public async Task Schnorr_Matches_VehicleCommand_HelloWorld_Vector()
    {
        byte[] scalar = new byte[32];
        scalar[0] = 3;
        byte[] message = "hello world"u8.ToArray();
        byte[] expected =
        [
            0x7c, 0xfd, 0xbe, 0xb5, 0xba, 0xa7, 0x30, 0x54, 0x04, 0x01, 0x55, 0x0b,
            0xde, 0xfa, 0x20, 0x97, 0x64, 0x53, 0xe8, 0x53, 0x9a, 0xe4, 0xb2, 0xf2,
            0x6c, 0xe3, 0x31, 0x25, 0x80, 0x1a, 0x08, 0xf9, 0x0e, 0xd2, 0x0c, 0x3d,
            0x84, 0x64, 0x97, 0xff, 0x82, 0xcc, 0x97, 0x72, 0xe3, 0xdb, 0x47, 0x03,
            0x98, 0x2f, 0x47, 0xbd, 0x0b, 0x0b, 0x89, 0xdf, 0xb9, 0xa4, 0x9c, 0xd2,
            0xe5, 0x24, 0x05, 0x46, 0x02, 0xb1, 0xe0, 0x5f, 0xbf, 0x95, 0xf5, 0x68,
            0x6f, 0xae, 0xa7, 0xa5, 0x80, 0x9e, 0xb9, 0x2f, 0x5e, 0xcc, 0x22, 0xea,
            0xe7, 0x4c, 0xec, 0xcc, 0x5e, 0x2a, 0x65, 0xdd, 0x67, 0xff, 0x20, 0xfc,
        ];

        byte[] signature = TeslaSchnorr.Sign(scalar, message);
        await Assert.That(Convert.ToHexString(signature)).IsEqualTo(Convert.ToHexString(expected));

        byte[] publicKey = NistP256.EncodeUncompressed(NistP256.MultiplyGenerator(NistP256.ReadUnsigned(scalar)));
        await Assert.That(TeslaSchnorr.Verify(publicKey, message, signature)).IsTrue();
        message[0] ^= 1;
        await Assert.That(TeslaSchnorr.Verify(publicKey, message, signature)).IsFalse();
    }

    [Test]
    public async Task Fleet_Telemetry_Jws_Uses_TeslaSs256_And_Fleet_Audience()
    {
        using PemVehiclePrivateKey key = PemVehiclePrivateKey.Create();
        FleetTelemetryConfig config = new FleetTelemetryConfigBuilder()
            .WithHostname("telemetry.example.com")
            .WithCertificateAuthority("-----BEGIN CERTIFICATE-----\nMIIB\n-----END CERTIFICATE-----")
            .AddField(Field.Soc, 60)
            .Build();

        string jws = FleetTelemetryJwsSigner.SignForFleet(key, config);
        string[] parts = jws.Split('.');
        await Assert.That(parts.Length).IsEqualTo(3);

        string headerJson = System.Text.Encoding.UTF8.GetString(Base64UrlDecode(parts[0]));
        await Assert.That(headerJson).Contains("Tesla.SS256");

        string payloadJson = System.Text.Encoding.UTF8.GetString(Base64UrlDecode(parts[1]));
        await Assert.That(payloadJson).Contains("com.tesla.fleet.TelemetryClient");
        await Assert.That(payloadJson).Contains("telemetry.example.com");

        byte[] signature = Base64UrlDecode(parts[2]);
        byte[] signingInput = System.Text.Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]);
        await Assert.That(TeslaSchnorr.Verify(key.ExportPublicKey(), signingInput, signature)).IsTrue();
    }

    private static byte[] Base64UrlDecode(string value)
    {
        string padded = value.Replace('-', '+').Replace('_', '/');
        padded = padded.PadRight(padded.Length + ((4 - (padded.Length % 4)) % 4), '=');
        return Convert.FromBase64String(padded);
    }
}
