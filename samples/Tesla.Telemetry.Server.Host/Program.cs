using Tesla.Telemetry.Server;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseSetting("urls", string.Empty);
builder.Configuration.AddEnvironmentVariables(prefix: "TESLA_TELEMETRY_");

TeslaTelemetryServerOptions options = new();
builder.Configuration.GetSection("TeslaTelemetry").Bind(options);
ApplyEnvironmentOverrides(options);
if (string.IsNullOrWhiteSpace(options.SharedSecret))
{
    options.SharedSecret = Environment.GetEnvironmentVariable("TESLA_TELEMETRY_SHARED_SECRET");
}

builder.Services.AddTeslaTelemetryServer(configured => Copy(options, configured));
builder.WebHost.ConfigureKestrel(kestrel => kestrel.ConfigureTeslaTelemetryKestrel(options));

WebApplication app = builder.Build();
app.MapTeslaTelemetryServer();
await app.RunAsync().ConfigureAwait(false);

static void ApplyEnvironmentOverrides(TeslaTelemetryServerOptions options)
{
    SetIfPresent("TESLA_TELEMETRY_MODE", value =>
    {
        if (Enum.TryParse(value, ignoreCase: true, out TeslaTelemetryAuthMode mode))
        {
            options.Mode = mode;
        }
    });
    SetIfPresent("TESLA_TELEMETRY_LISTEN_ADDRESS", value => options.ListenAddress = value);
    SetIfPresent("TESLA_TELEMETRY_PORT", value =>
    {
        if (int.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out int port))
        {
            options.Port = port;
        }
    });
    SetIfPresent("TESLA_TELEMETRY_CERT_PATH", value => options.ServerCertificatePath = value);
    SetIfPresent("TESLA_TELEMETRY_KEY_PATH", value => options.ServerCertificateKeyPath = value);
    SetIfPresent("TESLA_TELEMETRY_CA_BUNDLE_PATH", value => options.CaBundlePath = value);
    SetIfPresent("TESLA_TELEMETRY_CLIENT_CERT_HEADER", value => options.ClientCertificateHeaderName = value);
    SetIfPresent("TESLA_TELEMETRY_CLIENT_CERT_CHAIN_HEADER", value => options.ClientCertificateChainHeaderName = value);
    SetIfPresent("TESLA_TELEMETRY_SHARED_SECRET_HEADER", value => options.SharedSecretHeaderName = value);
    SetIfPresent("TESLA_TELEMETRY_SHARED_SECRET", value => options.SharedSecret = value);
    SetIfPresent("TESLA_TELEMETRY_JSONL_DIR", value => options.JsonLinesDirectory = value);
    SetIfPresent("TESLA_TELEMETRY_ALLOWED_VINS", value =>
        options.AllowedVins = [.. value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)]);
    SetIfPresent("TESLA_TELEMETRY_ALLOW_PAYLOAD_FALLBACK", value =>
        options.AllowTunnelPayloadFallback = bool.TryParse(value, out bool parsed) && parsed);
    SetIfPresent("TESLA_TELEMETRY_ALLOW_NON_LOOPBACK", value =>
        options.AllowNonLoopbackBind = bool.TryParse(value, out bool parsed) && parsed);
    SetIfPresent("TESLA_TELEMETRY_RAW_CAPTURE_DIR", value => options.RawCaptureDirectory = value);
}

static void SetIfPresent(string name, Action<string> apply)
{
    string? value = Environment.GetEnvironmentVariable(name);
    if (!string.IsNullOrWhiteSpace(value))
    {
        apply(value);
    }
}

static void Copy(TeslaTelemetryServerOptions source, TeslaTelemetryServerOptions destination)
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
    destination.RawCaptureDirectory = source.RawCaptureDirectory;
    destination.MaxMessageBytes = source.MaxMessageBytes;
    destination.RateLimitMessages = source.RateLimitMessages;
    destination.RateLimitWindow = source.RateLimitWindow;
    destination.MaxOdometerDeltaMiles = source.MaxOdometerDeltaMiles;
    destination.MaxLocationDeltaMiles = source.MaxLocationDeltaMiles;
}
