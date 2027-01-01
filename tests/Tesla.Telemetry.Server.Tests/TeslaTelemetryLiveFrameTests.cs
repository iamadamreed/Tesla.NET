using System.Net.WebSockets;
using System.Text.Json;
using Tesla.Telemetry.Server;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace Tesla.Telemetry.Server.Tests;

public sealed class TeslaTelemetryLiveFrameTests
{
    [Test]
    public async Task Fallback_Binds_Vin_From_Go_DeviceId_When_Payload_Vin_Is_Empty()
    {
        using IssuedCertificate authority = CertificateFactory.CreateCertificateAuthority();
        string captureDirectory = Path.Combine(Path.GetTempPath(), "tesla-raw-" + Guid.NewGuid().ToString("N"));
        TelemetryTestHost host = await TelemetryTestHost.StartAsync(options =>
        {
            options.Mode = TeslaTelemetryAuthMode.TunnelClientCert;
            options.SharedSecret = "test-shared-secret";
            options.CaBundlePath = WriteCa(authority);
            options.AllowTunnelPayloadFallback = true;
            options.AllowedVins = [CertificateFactory.SampleVin];
            options.RawCaptureDirectory = captureDirectory;
        }).ConfigureAwait(false);
        try
        {
            using ClientWebSocket socket = new();
            socket.Options.SetRequestHeader("X-Tesla-Telemetry-Proxy-Secret", "test-shared-secret");
            await socket.ConnectAsync(new Uri(ToWebSocket(host.BaseAddress) + "/"), CancellationToken.None).ConfigureAwait(false);
            await SendHexAsync(socket, TeslaGoFrames.EmptyPayloadVin).ConfigureAwait(false);
            byte[] ack = await ReceiveBinaryAsync(socket).ConfigureAwait(false);
            await Assert.That(Convert.ToHexString(ack).ToLowerInvariant()).IsEqualTo(TeslaGoFrames.AckNoMessageId);

            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
            TelemetrySinkRecord vehicle = await host.WaitForRecordAsync(
                static r => string.Equals(r.Kind, "VehicleData", StringComparison.Ordinal),
                timeout.Token).ConfigureAwait(false);
            await Assert.That(vehicle.Vin).IsEqualTo(CertificateFactory.SampleVin);

            TelemetrySinkRecord connectivity = await host.WaitForRecordAsync(
                static r => string.Equals(r.Kind, "Connectivity", StringComparison.Ordinal),
                timeout.Token).ConfigureAwait(false);
            await Assert.That(connectivity.Vin).IsEqualTo(CertificateFactory.SampleVin);

            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None).ConfigureAwait(false);
            await AssertCapturedFrameAsync(captureDirectory, TeslaGoFrames.EmptyPayloadVin).ConfigureAwait(false);
        }
        finally
        {
            await host.DisposeAsync().ConfigureAwait(false);
            DeleteIfExists(captureDirectory);
        }
    }

    [Test]
    public async Task Fallback_Rejects_DeviceId_That_Is_Not_Allow_Listed()
    {
        TelemetryTestHost host = await TelemetryTestHost.StartAsync(options =>
        {
            options.Mode = TeslaTelemetryAuthMode.TunnelPayload;
            options.AllowedVins = ["5YJ3E1EA0KF000002"];
        }).ConfigureAwait(false);
        try
        {
            using ClientWebSocket socket = new();
            await socket.ConnectAsync(new Uri(ToWebSocket(host.BaseAddress) + "/"), CancellationToken.None).ConfigureAwait(false);
            await SendHexAsync(socket, TeslaGoFrames.EmptyPayloadVin).ConfigureAwait(false);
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
    public async Task Fallback_Accepts_Alerts_Errors_Connectivity_And_SenderId_Only_Frames()
    {
        TelemetryTestHost host = await TelemetryTestHost.StartAsync(options =>
        {
            options.Mode = TeslaTelemetryAuthMode.TunnelPayload;
            options.AllowedVins = [CertificateFactory.SampleVin];
        }).ConfigureAwait(false);
        try
        {
            using ClientWebSocket socket = new();
            await socket.ConnectAsync(new Uri(ToWebSocket(host.BaseAddress) + "/"), CancellationToken.None).ConfigureAwait(false);

            await SendHexAsync(socket, TeslaGoFrames.AlertsEmptyVin).ConfigureAwait(false);
            _ = await ReceiveBinaryAsync(socket).ConfigureAwait(false);
            await SendHexAsync(socket, TeslaGoFrames.ErrorsEmptyVin).ConfigureAwait(false);
            _ = await ReceiveBinaryAsync(socket).ConfigureAwait(false);
            await SendHexAsync(socket, TeslaGoFrames.ConnectivityEmptyVin).ConfigureAwait(false);
            _ = await ReceiveBinaryAsync(socket).ConfigureAwait(false);
            await SendHexAsync(socket, TeslaGoFrames.SenderOnly).ConfigureAwait(false);
            _ = await ReceiveBinaryAsync(socket).ConfigureAwait(false);

            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
            TelemetrySinkRecord alerts = await host.WaitForRecordAsync(
                static r => string.Equals(r.Kind, "Alerts", StringComparison.Ordinal),
                timeout.Token).ConfigureAwait(false);
            TelemetrySinkRecord errors = await host.WaitForRecordAsync(
                static r => string.Equals(r.Kind, "Errors", StringComparison.Ordinal),
                timeout.Token).ConfigureAwait(false);
            TelemetrySinkRecord connectivity = await host.WaitForRecordAsync(
                static r => string.Equals(r.Kind, "Connectivity", StringComparison.Ordinal) &&
                            r.Fields.ContainsKey("status"),
                timeout.Token).ConfigureAwait(false);
            TelemetrySinkRecord vehicle = await host.WaitForRecordAsync(
                static r => string.Equals(r.Kind, "VehicleData", StringComparison.Ordinal),
                timeout.Token).ConfigureAwait(false);

            await Assert.That(alerts.Vin).IsEqualTo(CertificateFactory.SampleVin);
            await Assert.That(errors.Vin).IsEqualTo(CertificateFactory.SampleVin);
            await Assert.That(connectivity.Vin).IsEqualTo(CertificateFactory.SampleVin);
            await Assert.That(vehicle.Vin).IsEqualTo(CertificateFactory.SampleVin);
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            await host.DisposeAsync().ConfigureAwait(false);
        }
    }

    private static string WriteCa(IssuedCertificate authority)
    {
        string temp = Path.Combine(Path.GetTempPath(), "tesla-ca-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        string caPath = Path.Combine(temp, "ca.pem");
        CertificateFactory.WriteCaBundle(authority, caPath);
        return caPath;
    }

    private static async Task SendHexAsync(ClientWebSocket socket, string hex)
    {
        byte[] frame = Convert.FromHexString(hex);
        await socket.SendAsync(frame, WebSocketMessageType.Binary, endOfMessage: true, CancellationToken.None).ConfigureAwait(false);
    }

    private static async Task<byte[]> ReceiveBinaryAsync(ClientWebSocket socket)
    {
        byte[] buffer = new byte[64 * 1024];
        WebSocketReceiveResult result = await socket.ReceiveAsync(buffer, CancellationToken.None).ConfigureAwait(false);
        return buffer.AsSpan(0, result.Count).ToArray();
    }

    private static async Task AssertCapturedFrameAsync(string directory, string hex)
    {
        string path = Path.Combine(directory, "raw-frames.jsonl");
        string[] lines = await File.ReadAllLinesAsync(path).ConfigureAwait(false);
        await Assert.That(lines.Length).IsGreaterThan(0);
        using JsonDocument document = JsonDocument.Parse(lines[0]);
        string? receivedAt = document.RootElement.GetProperty("received_at").GetString();
        string? frameBase64 = document.RootElement.GetProperty("frame_base64").GetString();
        await Assert.That(string.IsNullOrWhiteSpace(receivedAt)).IsFalse();
        await Assert.That(Convert.ToHexString(Convert.FromBase64String(frameBase64!)).ToLowerInvariant()).IsEqualTo(hex);
    }

    private static string ToWebSocket(string httpAddress) =>
        httpAddress.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? "wss://" + httpAddress["https://".Length..]
            : "ws://" + httpAddress["http://".Length..];

    private static void DeleteIfExists(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (IOException)
        {
        }
    }
}
