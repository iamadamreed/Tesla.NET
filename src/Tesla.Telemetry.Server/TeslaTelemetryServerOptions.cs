namespace Tesla.Telemetry.Server;

/// <summary>
/// Configuration for <see cref="TeslaTelemetryServer"/>.
/// </summary>
public sealed class TeslaTelemetryServerOptions
{
    /// <summary>Gets or sets the authentication mode. Defaults to <see cref="TeslaTelemetryAuthMode.TunnelClientCert"/>.</summary>
    public TeslaTelemetryAuthMode Mode { get; set; } = TeslaTelemetryAuthMode.TunnelClientCert;

    /// <summary>
    /// Gets or sets the bind address. Tunnel modes default to <c>127.0.0.1</c>.
    /// Compose deployments may bind <c>0.0.0.0</c> on a private network with no published host ports.
    /// </summary>
    public string ListenAddress { get; set; } = "127.0.0.1";

    /// <summary>Gets or sets the listen port. Tunnel modes default to 8080. Direct mTLS defaults to 4443.</summary>
    public int Port { get; set; } = 8080;

    /// <summary>Gets or sets the server certificate path for <see cref="TeslaTelemetryAuthMode.DirectMtls"/>.</summary>
    public string? ServerCertificatePath { get; set; }

    /// <summary>Gets or sets the server private-key path for <see cref="TeslaTelemetryAuthMode.DirectMtls"/>.</summary>
    public string? ServerCertificateKeyPath { get; set; }

    /// <summary>Gets or sets an optional CA bundle path. When empty, the vendored Tesla production bundle is used.</summary>
    public string? CaBundlePath { get; set; }

    /// <summary>Gets or sets whether to use the vendored engineering CA bundle instead of production.</summary>
    public bool UseEngineeringCa { get; set; }

    /// <summary>Gets or sets the RFC 9440 leaf-certificate header name.</summary>
    public string ClientCertificateHeaderName { get; set; } = "Client-Cert";

    /// <summary>Gets or sets the RFC 9440 chain header name.</summary>
    public string ClientCertificateChainHeaderName { get; set; } = "Client-Cert-Chain";

    /// <summary>
    /// Gets or sets the optional Cloudflare Access forwarding header used by setup B.
    /// </summary>
    public string AccessClientCertificateHeaderName { get; set; } = "Cf-Client-Cert-Der-Base64";

    /// <summary>Gets or sets the shared-secret header name injected by a Cloudflare Transform Rule.</summary>
    public string SharedSecretHeaderName { get; set; } = "X-Tesla-Telemetry-Proxy-Secret";

    /// <summary>Gets or sets the shared-secret value. Required in <see cref="TeslaTelemetryAuthMode.TunnelClientCert"/>.</summary>
    public string? SharedSecret { get; set; }

    /// <summary>
    /// Gets or sets whether TunnelClientCert may fall back to TunnelPayload when no client certificate is present.
    /// </summary>
    public bool AllowTunnelPayloadFallback { get; set; }

    /// <summary>Gets or sets the VIN allow-list used by TunnelPayload and fallback.</summary>
    public IList<string> AllowedVins { get; set; } = [];

    /// <summary>Gets or sets whether a non-loopback bind is allowed, for example on a private compose network.</summary>
    public bool AllowNonLoopbackBind { get; set; }

    /// <summary>Gets or sets the JSON Lines output directory. When empty, the file sink is not registered by the sample defaults.</summary>
    public string? JsonLinesDirectory { get; set; }

    /// <summary>
    /// Gets or sets whether the JSON Lines sink is registered when <see cref="JsonLinesDirectory"/> is set.
    /// Defaults to <see langword="true"/> so existing directory-based configuration keeps writing JSON Lines.
    /// </summary>
    public bool JsonLinesEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets the SQLite database path. When empty, the SQLite sink is not registered.
    /// Sample and Compose defaults use <c>/data/db/telemetry.db</c>.
    /// </summary>
    public string? SqlitePath { get; set; }

    /// <summary>
    /// Gets or sets whether the SQLite sink is registered when <see cref="SqlitePath"/> is set.
    /// Defaults to <see langword="true"/>.
    /// </summary>
    public bool SqliteEnabled { get; set; } = true;

    /// <summary>Gets or sets the SQLite busy timeout in milliseconds. Defaults to 5000.</summary>
    public int SqliteBusyTimeoutMilliseconds { get; set; } = 5000;

    /// <summary>Gets or sets the maximum number of queued SQLite writes committed in one transaction.</summary>
    public int SqliteBatchSize { get; set; } = 64;

    /// <summary>Gets or sets how long the SQLite writer waits to fill a batch.</summary>
    public TimeSpan SqliteFlushInterval { get; set; } = TimeSpan.FromMilliseconds(25);

    /// <summary>
    /// Gets or sets an optional directory for raw WebSocket frame capture.
    /// When set, each received binary frame is appended as JSON Lines with a timestamp and base64 payload.
    /// </summary>
    public string? RawCaptureDirectory { get; set; }

    /// <summary>Gets or sets the maximum accepted WebSocket frame size. Matches fleet-telemetry's 1 MiB limit.</summary>
    public int MaxMessageBytes { get; set; } = 1_000_000;

    /// <summary>Gets or sets the per-connection message budget inside <see cref="RateLimitWindow"/>.</summary>
    public int RateLimitMessages { get; set; } = 100;

    /// <summary>Gets or sets the per-connection rate-limit window.</summary>
    public TimeSpan RateLimitWindow { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>Gets or sets the maximum plausible odometer increase, in miles, between consecutive records.</summary>
    public double MaxOdometerDeltaMiles { get; set; } = 20;

    /// <summary>Gets or sets the maximum plausible location jump, in miles, between consecutive records.</summary>
    public double MaxLocationDeltaMiles { get; set; } = 20;
}
