using Tesla.Telemetry.Server;

if (args.Length > 0 && string.Equals(args[0], "import", StringComparison.OrdinalIgnoreCase))
{
    return await RunImportAsync(args).ConfigureAwait(false);
}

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
return 0;

static async Task<int> RunImportAsync(string[] args)
{
    string? jsonl = ReadOption(args, "--jsonl") ??
                    Environment.GetEnvironmentVariable("TESLA_TELEMETRY_JSONL_FILE") ??
                    CombineIfDirectory(Environment.GetEnvironmentVariable("TESLA_TELEMETRY_JSONL_DIR"), "telemetry.jsonl");
    string? raw = ReadOption(args, "--raw") ??
                  Environment.GetEnvironmentVariable("TESLA_TELEMETRY_RAW_CAPTURE_FILE") ??
                  CombineIfDirectory(Environment.GetEnvironmentVariable("TESLA_TELEMETRY_RAW_CAPTURE_DIR"), "raw-frames.jsonl");
    string database = ReadOption(args, "--db") ??
                      Environment.GetEnvironmentVariable("TESLA_TELEMETRY_SQLITE_PATH") ??
                      "/data/db/telemetry.db";

    if (string.IsNullOrWhiteSpace(jsonl) && string.IsNullOrWhiteSpace(raw))
    {
        await Console.Error.WriteLineAsync(
            "Usage: import --db /data/db/telemetry.db --jsonl /data/jsonl/telemetry.jsonl [--raw /data/jsonl/raw/raw-frames.jsonl]").ConfigureAwait(false);
        return 1;
    }

    using TelemetryJsonLinesImporter importer = new(database, TimeProvider.System);
    TelemetryImportResult result = await importer.ImportAsync(jsonl, raw).ConfigureAwait(false);
    await Console.Out.WriteLineAsync(
        "Imported records=" + result.RecordsInserted.ToString(System.Globalization.CultureInfo.InvariantCulture) +
        " skipped=" + result.RecordsSkipped.ToString(System.Globalization.CultureInfo.InvariantCulture) +
        " raw_frames=" + result.RawFramesInserted.ToString(System.Globalization.CultureInfo.InvariantCulture) +
        " raw_skipped=" + result.RawFramesSkipped.ToString(System.Globalization.CultureInfo.InvariantCulture)).ConfigureAwait(false);
    return 0;
}

static string? ReadOption(string[] args, string name)
{
    for (int i = 0; i < args.Length - 1; i++)
    {
        if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
        {
            return args[i + 1];
        }
    }

    return null;
}

static string? CombineIfDirectory(string? directory, string fileName) =>
    string.IsNullOrWhiteSpace(directory) ? null : Path.Combine(directory, fileName);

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
    SetIfPresent("TESLA_TELEMETRY_JSONL_ENABLED", value =>
        options.JsonLinesEnabled = !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase) &&
                                   !string.Equals(value, "0", StringComparison.Ordinal));
    SetIfPresent("TESLA_TELEMETRY_SQLITE_PATH", value => options.SqlitePath = value);
    SetIfPresent("TESLA_TELEMETRY_SQLITE_ENABLED", value =>
        options.SqliteEnabled = !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase) &&
                                !string.Equals(value, "0", StringComparison.Ordinal));
    SetIfPresent("TESLA_TELEMETRY_SQLITE_BUSY_TIMEOUT_MS", value =>
    {
        if (int.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out int timeout))
        {
            options.SqliteBusyTimeoutMilliseconds = timeout;
        }
    });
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
