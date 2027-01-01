using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Tesla.Telemetry.Server;

namespace Tesla.Telemetry.Server.Tests;

internal sealed class TelemetryTestHost : IAsyncDisposable
{
    private TelemetryTestHost(WebApplication app, ChannelTelemetrySink sink, string baseAddress, string tempDirectory)
    {
        App = app;
        Sink = sink;
        BaseAddress = baseAddress;
        TempDirectory = tempDirectory;
    }

    public WebApplication App { get; }

    public ChannelTelemetrySink Sink { get; }

    public string BaseAddress { get; }

    public string TempDirectory { get; }

    public static async Task<TelemetryTestHost> StartAsync(Action<TeslaTelemetryServerOptions> configure)
    {
        string tempDirectory = Path.Combine(Path.GetTempPath(), "tesla-telemetry-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDirectory);

        TeslaTelemetryServerOptions options = new()
        {
            ListenAddress = "127.0.0.1",
            Port = GetFreePort(),
            JsonLinesDirectory = null,
        };
        configure(options);

        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.WebHost.UseSetting("urls", string.Empty);
        builder.Services.AddTeslaTelemetryServer(configured => Copy(options, configured));
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.ConfigureTeslaTelemetryKestrel(options));
        WebApplication app = builder.Build();
        app.MapTeslaTelemetryServer();
        await app.StartAsync().ConfigureAwait(false);

        ChannelTelemetrySink sink = app.Services.GetRequiredService<ChannelTelemetrySink>();
        string address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        return new TelemetryTestHost(app, sink, address.TrimEnd('/'), tempDirectory);
    }

    public async ValueTask DisposeAsync()
    {
        await App.StopAsync().ConfigureAwait(false);
        await App.DisposeAsync().ConfigureAwait(false);
        try
        {
            Directory.Delete(TempDirectory, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    public async Task<TelemetrySinkRecord> WaitForRecordAsync(Func<TelemetrySinkRecord, bool> predicate, CancellationToken cancellationToken)
    {
        await foreach (TelemetrySinkRecord record in Sink.ReadAllAsync(cancellationToken).ConfigureAwait(false))
        {
            if (predicate(record))
            {
                return record;
            }
        }

        throw new InvalidOperationException("The telemetry sink completed before a matching record arrived.");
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
        destination.ServerCertificatePath = source.ServerCertificatePath;
        destination.ServerCertificateKeyPath = source.ServerCertificateKeyPath;
        destination.CaBundlePath = source.CaBundlePath;
        destination.UseEngineeringCa = source.UseEngineeringCa;
        destination.ClientCertificateHeaderName = source.ClientCertificateHeaderName;
        destination.ClientCertificateChainHeaderName = source.ClientCertificateChainHeaderName;
        destination.AccessClientCertificateHeaderName = source.AccessClientCertificateHeaderName;
        destination.SharedSecretHeaderName = source.SharedSecretHeaderName;
        destination.SharedSecret = source.SharedSecret;
        destination.AllowTunnelPayloadFallback = source.AllowTunnelPayloadFallback;
        destination.AllowedVins = source.AllowedVins;
        destination.AllowNonLoopbackBind = source.AllowNonLoopbackBind;
        destination.JsonLinesDirectory = source.JsonLinesDirectory;
        destination.JsonLinesEnabled = source.JsonLinesEnabled;
        destination.SqlitePath = source.SqlitePath;
        destination.SqliteEnabled = source.SqliteEnabled;
        destination.SqliteBusyTimeoutMilliseconds = source.SqliteBusyTimeoutMilliseconds;
        destination.SqliteBatchSize = source.SqliteBatchSize;
        destination.SqliteFlushInterval = source.SqliteFlushInterval;
        destination.RawCaptureDirectory = source.RawCaptureDirectory;
        destination.MaxMessageBytes = source.MaxMessageBytes;
        destination.RateLimitMessages = source.RateLimitMessages;
        destination.RateLimitWindow = source.RateLimitWindow;
        destination.MaxOdometerDeltaMiles = source.MaxOdometerDeltaMiles;
        destination.MaxLocationDeltaMiles = source.MaxLocationDeltaMiles;
    }
}
