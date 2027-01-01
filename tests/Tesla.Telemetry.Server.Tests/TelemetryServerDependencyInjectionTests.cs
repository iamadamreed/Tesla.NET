using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Tesla.Telemetry.Server;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace Tesla.Telemetry.Server.Tests;

public sealed class TelemetryServerDependencyInjectionTests
{
    [Test]
    public async Task AddTeslaTelemetryServer_Builds_Host_And_Resolves_Default_Sinks()
    {
        string jsonl = Path.Combine(Path.GetTempPath(), "tesla-di-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(jsonl);
        TeslaTelemetryServerOptions options = new()
        {
            SharedSecret = "test-shared-secret",
            ListenAddress = "127.0.0.1",
            Port = GetFreePort(),
            JsonLinesDirectory = jsonl,
        };

        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.WebHost.UseSetting("urls", string.Empty);
        builder.Services.AddTeslaTelemetryServer(configured => Copy(options, configured));
        builder.Services.AddTeslaTelemetryServer(configured => Copy(options, configured));
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.ConfigureTeslaTelemetryKestrel(options));

        WebApplication app = builder.Build();
        app.MapTeslaTelemetryServer();
        await app.StartAsync().ConfigureAwait(false);
        try
        {
            ChannelTelemetrySink channel = app.Services.GetRequiredService<ChannelTelemetrySink>();
            LoggingTelemetrySink logging = app.Services.GetRequiredService<LoggingTelemetrySink>();
            JsonLinesFileTelemetrySink jsonLines = app.Services.GetRequiredService<JsonLinesFileTelemetrySink>();
            TeslaTelemetryServer server = app.Services.GetRequiredService<TeslaTelemetryServer>();
            ITelemetrySink[] sinks = [.. app.Services.GetServices<ITelemetrySink>()];
            IHostedService[] hostedServices = [.. app.Services.GetServices<IHostedService>()];

            await Assert.That(channel).IsNotNull();
            await Assert.That(logging).IsNotNull();
            await Assert.That(jsonLines).IsNotNull();
            await Assert.That(server).IsNotNull();
            await Assert.That(hostedServices.Length).IsGreaterThan(0);
            await Assert.That(sinks.Length).IsEqualTo(3);
            await Assert.That(sinks.Count(static sink => sink is ChannelTelemetrySink)).IsEqualTo(1);
            await Assert.That(sinks.Count(static sink => sink is LoggingTelemetrySink)).IsEqualTo(1);
            await Assert.That(sinks.Count(static sink => sink is JsonLinesFileTelemetrySink)).IsEqualTo(1);
            await Assert.That(ReferenceEquals(sinks.OfType<ChannelTelemetrySink>().Single(), channel)).IsTrue();
            await Assert.That(ReferenceEquals(sinks.OfType<LoggingTelemetrySink>().Single(), logging)).IsTrue();
            await Assert.That(ReferenceEquals(sinks.OfType<JsonLinesFileTelemetrySink>().Single(), jsonLines)).IsTrue();

            using HttpClient client = new();
            client.DefaultRequestHeaders.TryAddWithoutValidation("X-Tesla-Telemetry-Proxy-Secret", options.SharedSecret);
            string status = await client.GetStringAsync("http://127.0.0.1:" + options.Port.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/status").ConfigureAwait(false);
            await Assert.That(string.Equals(status, "mtls ok; client-cert missing", StringComparison.Ordinal)).IsTrue();
        }
        finally
        {
            await app.StopAsync().ConfigureAwait(false);
            await app.DisposeAsync().ConfigureAwait(false);
            try
            {
                Directory.Delete(jsonl, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }

    private static int GetFreePort()
    {
        TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static void Copy(TeslaTelemetryServerOptions source, TeslaTelemetryServerOptions destination)
    {
        destination.Mode = source.Mode;
        destination.ListenAddress = source.ListenAddress;
        destination.Port = source.Port;
        destination.SharedSecret = source.SharedSecret;
        destination.JsonLinesDirectory = source.JsonLinesDirectory;
        destination.JsonLinesEnabled = source.JsonLinesEnabled;
        destination.SqlitePath = source.SqlitePath;
        destination.SqliteEnabled = source.SqliteEnabled;
    }
}
