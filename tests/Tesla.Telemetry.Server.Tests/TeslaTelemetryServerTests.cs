using System.Net;
using System.Net.WebSockets;
using System.Security.Cryptography.X509Certificates;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using Telemetry.VehicleData;
using Field = Telemetry.VehicleData.Field;
using Value = Telemetry.VehicleData.Value;
using Tesla.Telemetry.Server;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace Tesla.Telemetry.Server.Tests;

public sealed class TeslaTelemetryServerTests
{
    private const string SharedSecret = "test-shared-secret";

    [Test]
    public async Task TunnelClientCert_Accepts_Valid_Cert_And_Matching_Vin()
    {
        using IssuedCertificate authority = CertificateFactory.CreateCertificateAuthority();
        using IssuedCertificate vehicle = CertificateFactory.CreateVehicleCertificate(authority);
        TelemetryTestHost host = await StartTunnelClientCertAsync(authority).ConfigureAwait(false);
        try
        {
            using HttpClient client = CreateHttpClient();
            AddTunnelHeaders(client, vehicle.Certificate);
            string status = await client.GetStringAsync(host.BaseAddress + "/status").ConfigureAwait(false);
            await Assert.That(string.Equals(status, "mtls ok; client-cert forwarded", StringComparison.Ordinal)).IsTrue();

            using ClientWebSocket socket = new();
            AddTunnelHeaders(socket, vehicle.Certificate);
            await socket.ConnectAsync(new Uri(ToWebSocket(host.BaseAddress) + "/"), CancellationToken.None).ConfigureAwait(false);
            await SendVehicleDataAsync(socket, CertificateFactory.SampleVin).ConfigureAwait(false);
            byte[] ack = await ReceiveBinaryAsync(socket).ConfigureAwait(false);
            await Assert.That(FleetTelemetryStreamCodec.ReadMessageType(ack)).IsEqualTo(FleetTelemetryStreamCodec.MessageFlatbuffersStreamAck);

            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
            TelemetrySinkRecord record = await host.WaitForRecordAsync(
                static r => string.Equals(r.Kind, "VehicleData", StringComparison.Ordinal),
                timeout.Token).ConfigureAwait(false);
            await Assert.That(string.Equals(record.Vin, CertificateFactory.SampleVin, StringComparison.Ordinal)).IsTrue();
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            await host.DisposeAsync().ConfigureAwait(false);
        }
    }

    [Test]
    public async Task TunnelClientCert_Rejects_Missing_Cert_Secret_Wrong_Ca_Expired_And_Vin_Mismatch()
    {
        using IssuedCertificate authority = CertificateFactory.CreateCertificateAuthority();
        using IssuedCertificate otherAuthority = CertificateFactory.CreateCertificateAuthority("Other CA");
        using IssuedCertificate vehicle = CertificateFactory.CreateVehicleCertificate(authority);
        using IssuedCertificate wrongCaVehicle = CertificateFactory.CreateVehicleCertificate(otherAuthority);
        using IssuedCertificate expired = CertificateFactory.CreateVehicleCertificate(
            authority,
            notBefore: DateTimeOffset.UtcNow.AddDays(-10),
            notAfter: DateTimeOffset.UtcNow.AddDays(-1));
        TelemetryTestHost host = await StartTunnelClientCertAsync(authority).ConfigureAwait(false);
        try
        {
            using HttpClient missingSecret = new();
            missingSecret.DefaultRequestHeaders.TryAddWithoutValidation("Client-Cert", CertificateFactory.ToRfc9440(vehicle.Certificate));
            HttpResponseMessage missingSecretResponse = await missingSecret.GetAsync(host.BaseAddress + "/").ConfigureAwait(false);
            await Assert.That((int)missingSecretResponse.StatusCode).IsEqualTo((int)HttpStatusCode.Unauthorized);

            using HttpClient missingCert = CreateHttpClient();
            HttpResponseMessage missingCertResponse = await missingCert.GetAsync(host.BaseAddress + "/").ConfigureAwait(false);
            await Assert.That((int)missingCertResponse.StatusCode).IsEqualTo((int)HttpStatusCode.Unauthorized);

            using HttpClient wrongCa = CreateHttpClient();
            AddTunnelHeaders(wrongCa, wrongCaVehicle.Certificate);
            HttpResponseMessage wrongCaResponse = await wrongCa.GetAsync(host.BaseAddress + "/").ConfigureAwait(false);
            await Assert.That((int)wrongCaResponse.StatusCode).IsEqualTo((int)HttpStatusCode.Unauthorized);

            using HttpClient expiredClient = CreateHttpClient();
            AddTunnelHeaders(expiredClient, expired.Certificate);
            HttpResponseMessage expiredResponse = await expiredClient.GetAsync(host.BaseAddress + "/").ConfigureAwait(false);
            await Assert.That((int)expiredResponse.StatusCode).IsEqualTo((int)HttpStatusCode.Unauthorized);

            using ClientWebSocket socket = new();
            AddTunnelHeaders(socket, vehicle.Certificate);
            await socket.ConnectAsync(new Uri(ToWebSocket(host.BaseAddress) + "/"), CancellationToken.None).ConfigureAwait(false);
            await SendVehicleDataAsync(socket, "5YJ3E1EA0KF000002").ConfigureAwait(false);
            byte[] ack = await ReceiveBinaryAsync(socket).ConfigureAwait(false);
            await Assert.That(FleetTelemetryStreamCodec.ReadMessageType(ack)).IsEqualTo(FleetTelemetryStreamCodec.MessageFlatbuffersStreamAck);

            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(2));
            bool sawVehicleData = false;
            try
            {
                await host.WaitForRecordAsync(
                    static r => string.Equals(r.Kind, "VehicleData", StringComparison.Ordinal),
                    timeout.Token).ConfigureAwait(false);
                sawVehicleData = true;
            }
            catch (OperationCanceledException)
            {
            }

            await Assert.That(sawVehicleData).IsFalse();
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            await host.DisposeAsync().ConfigureAwait(false);
        }
    }

    [Test]
    public async Task TunnelClientCert_Falls_Back_To_Payload_When_Allowed()
    {
        using IssuedCertificate authority = CertificateFactory.CreateCertificateAuthority();
        TelemetryTestHost host = await StartTunnelClientCertAsync(authority, allowFallback: true, allowedVins: [CertificateFactory.SampleVin]).ConfigureAwait(false);
        try
        {
            using ClientWebSocket socket = new();
            socket.Options.SetRequestHeader("X-Tesla-Telemetry-Proxy-Secret", SharedSecret);
            await socket.ConnectAsync(new Uri(ToWebSocket(host.BaseAddress) + "/"), CancellationToken.None).ConfigureAwait(false);
            await SendVehicleDataAsync(socket, CertificateFactory.SampleVin).ConfigureAwait(false);
            _ = await ReceiveBinaryAsync(socket).ConfigureAwait(false);

            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
            TelemetrySinkRecord record = await host.WaitForRecordAsync(
                static r => string.Equals(r.Kind, "VehicleData", StringComparison.Ordinal),
                timeout.Token).ConfigureAwait(false);
            await Assert.That(string.Equals(record.Vin, CertificateFactory.SampleVin, StringComparison.Ordinal)).IsTrue();
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            await host.DisposeAsync().ConfigureAwait(false);
        }
    }

    [Test]
    public async Task TunnelPayload_Uses_Allow_List()
    {
        TelemetryTestHost host = await TelemetryTestHost.StartAsync(options =>
        {
            options.Mode = TeslaTelemetryAuthMode.TunnelPayload;
            options.AllowedVins = [CertificateFactory.SampleVin];
        }).ConfigureAwait(false);
        try
        {
            using ClientWebSocket allowed = new();
            await allowed.ConnectAsync(new Uri(ToWebSocket(host.BaseAddress) + "/"), CancellationToken.None).ConfigureAwait(false);
            await SendVehicleDataAsync(allowed, CertificateFactory.SampleVin).ConfigureAwait(false);
            _ = await ReceiveBinaryAsync(allowed).ConfigureAwait(false);
            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
            TelemetrySinkRecord record = await host.WaitForRecordAsync(
                static r => string.Equals(r.Kind, "VehicleData", StringComparison.Ordinal),
                timeout.Token).ConfigureAwait(false);
            await Assert.That(string.Equals(record.Vin, CertificateFactory.SampleVin, StringComparison.Ordinal)).IsTrue();
            await allowed.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None).ConfigureAwait(false);

            using ClientWebSocket denied = new();
            await denied.ConnectAsync(new Uri(ToWebSocket(host.BaseAddress) + "/"), CancellationToken.None).ConfigureAwait(false);
            await SendVehicleDataAsync(denied, "5YJ3E1EA0KF000002").ConfigureAwait(false);
            _ = await ReceiveBinaryAsync(denied).ConfigureAwait(false);
            await denied.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            await host.DisposeAsync().ConfigureAwait(false);
        }
    }

    [Test]
    public async Task DirectMtls_Accepts_Valid_Client_Certificate()
    {
        using IssuedCertificate authority = CertificateFactory.CreateCertificateAuthority();
        using IssuedCertificate vehicle = CertificateFactory.CreateVehicleCertificate(authority);
        using IssuedCertificate server = CertificateFactory.CreateServerCertificate();
        string temp = Path.Combine(Path.GetTempPath(), "tesla-direct-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        string caPath = Path.Combine(temp, "ca.pem");
        string certPath = Path.Combine(temp, "server.pem");
        string keyPath = Path.Combine(temp, "server.key");
        CertificateFactory.WriteCaBundle(authority, caPath);
        CertificateFactory.WritePem(server, certPath, keyPath);

        TelemetryTestHost host = await TelemetryTestHost.StartAsync(options =>
        {
            options.Mode = TeslaTelemetryAuthMode.DirectMtls;
            options.CaBundlePath = caPath;
            options.ServerCertificatePath = certPath;
            options.ServerCertificateKeyPath = keyPath;
        }).ConfigureAwait(false);
        try
        {
            using X509Certificate2 clientCertificate = CertificateFactory.LoadForTls(vehicle);
            using ClientWebSocket socket = new();
            socket.Options.ClientCertificates.Add(clientCertificate);
            socket.Options.RemoteCertificateValidationCallback = (_, certificate, _, _) =>
                certificate is not null &&
                string.Equals(certificate.GetCertHashString(), server.Certificate.GetCertHashString(), StringComparison.OrdinalIgnoreCase);
            await socket.ConnectAsync(new Uri(ToWebSocket(host.BaseAddress) + "/"), CancellationToken.None).ConfigureAwait(false);
            await SendVehicleDataAsync(socket, CertificateFactory.SampleVin).ConfigureAwait(false);
            byte[] ack = await ReceiveBinaryAsync(socket).ConfigureAwait(false);
            await Assert.That(FleetTelemetryStreamCodec.ReadMessageType(ack)).IsEqualTo(FleetTelemetryStreamCodec.MessageFlatbuffersStreamAck);

            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
            TelemetrySinkRecord record = await host.WaitForRecordAsync(
                static r => string.Equals(r.Kind, "VehicleData", StringComparison.Ordinal),
                timeout.Token).ConfigureAwait(false);
            await Assert.That(string.Equals(record.Vin, CertificateFactory.SampleVin, StringComparison.Ordinal)).IsTrue();
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            await host.DisposeAsync().ConfigureAwait(false);
            Directory.Delete(temp, recursive: true);
        }
    }

    [Test]
    public async Task DirectMtls_Rejects_Certificate_From_Unknown_Ca()
    {
        using IssuedCertificate authority = CertificateFactory.CreateCertificateAuthority();
        using IssuedCertificate otherAuthority = CertificateFactory.CreateCertificateAuthority("Other CA");
        using IssuedCertificate vehicle = CertificateFactory.CreateVehicleCertificate(otherAuthority);
        using IssuedCertificate server = CertificateFactory.CreateServerCertificate();
        string temp = Path.Combine(Path.GetTempPath(), "tesla-direct-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        string caPath = Path.Combine(temp, "ca.pem");
        string certPath = Path.Combine(temp, "server.pem");
        string keyPath = Path.Combine(temp, "server.key");
        CertificateFactory.WriteCaBundle(authority, caPath);
        CertificateFactory.WritePem(server, certPath, keyPath);

        TelemetryTestHost host = await TelemetryTestHost.StartAsync(options =>
        {
            options.Mode = TeslaTelemetryAuthMode.DirectMtls;
            options.CaBundlePath = caPath;
            options.ServerCertificatePath = certPath;
            options.ServerCertificateKeyPath = keyPath;
        }).ConfigureAwait(false);
        try
        {
            using X509Certificate2 clientCertificate = CertificateFactory.LoadForTls(vehicle);
            using HttpClientHandler handler = new()
            {
                ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator,
            };
            handler.ClientCertificates.Add(clientCertificate);
            using HttpClient client = new(handler);
            HttpResponseMessage response = await client.GetAsync(host.BaseAddress + "/").ConfigureAwait(false);
            await Assert.That((int)response.StatusCode).IsEqualTo((int)HttpStatusCode.Unauthorized);
        }
        finally
        {
            await host.DisposeAsync().ConfigureAwait(false);
            Directory.Delete(temp, recursive: true);
        }
    }

    private static async Task<TelemetryTestHost> StartTunnelClientCertAsync(
        IssuedCertificate authority,
        bool allowFallback = false,
        IList<string>? allowedVins = null)
    {
        string temp = Path.Combine(Path.GetTempPath(), "tesla-ca-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        string caPath = Path.Combine(temp, "ca.pem");
        CertificateFactory.WriteCaBundle(authority, caPath);
        return await TelemetryTestHost.StartAsync(options =>
        {
            options.Mode = TeslaTelemetryAuthMode.TunnelClientCert;
            options.SharedSecret = SharedSecret;
            options.CaBundlePath = caPath;
            options.AllowTunnelPayloadFallback = allowFallback;
            options.AllowedVins = allowedVins ?? [];
        }).ConfigureAwait(false);
    }

    private static HttpClient CreateHttpClient()
    {
        HttpClient client = new();
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-Tesla-Telemetry-Proxy-Secret", SharedSecret);
        return client;
    }

    private static void AddTunnelHeaders(HttpClient client, X509Certificate2 certificate) =>
        client.DefaultRequestHeaders.TryAddWithoutValidation("Client-Cert", CertificateFactory.ToRfc9440(certificate));

    private static void AddTunnelHeaders(ClientWebSocket socket, X509Certificate2 certificate)
    {
        socket.Options.SetRequestHeader("X-Tesla-Telemetry-Proxy-Secret", SharedSecret);
        socket.Options.SetRequestHeader("Client-Cert", CertificateFactory.ToRfc9440(certificate));
    }

    private static string ToWebSocket(string httpAddress) =>
        httpAddress.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? "wss://" + httpAddress["https://".Length..]
            : "ws://" + httpAddress["http://".Length..];

    private static async Task SendVehicleDataAsync(ClientWebSocket socket, string vin)
    {
        Payload payload = new()
        {
            Vin = vin,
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
        byte[] frame = FleetTelemetryStreamCodec.EncodeStream(
            "txid-1"u8,
            "V",
            payload.ToByteArray(),
            "vehicle_device." + vin,
            vin,
            1700000000,
            "msg-1"u8);
        await socket.SendAsync(frame, WebSocketMessageType.Binary, endOfMessage: true, CancellationToken.None).ConfigureAwait(false);
    }

    private static async Task<byte[]> ReceiveBinaryAsync(ClientWebSocket socket)
    {
        byte[] buffer = new byte[64 * 1024];
        WebSocketReceiveResult result = await socket.ReceiveAsync(buffer, CancellationToken.None).ConfigureAwait(false);
        return buffer.AsSpan(0, result.Count).ToArray();
    }
}
