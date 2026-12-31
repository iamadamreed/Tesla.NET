namespace Tesla.Telemetry.Server;

/// <summary>
/// Authentication mode for the self-hosted Fleet Telemetry receiver.
/// </summary>
public enum TeslaTelemetryAuthMode
{
    /// <summary>
    /// Default cloudflared mode. Cloudflare requests the vehicle certificate, forwards it in RFC 9440 headers,
    /// and this server validates the chain against Tesla's vehicle CA.
    /// </summary>
    TunnelClientCert = 0,

    /// <summary>
    /// Fallback when the Cloudflare plan does not populate client-certificate fields.
    /// Identity comes from the VIN inside each decoded protobuf record.
    /// </summary>
    TunnelPayload = 1,

    /// <summary>
    /// Direct mutual TLS. Kestrel requires a client certificate and validates it against Tesla's vehicle CA.
    /// </summary>
    DirectMtls = 2,
}
