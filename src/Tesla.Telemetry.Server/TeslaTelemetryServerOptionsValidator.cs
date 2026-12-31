using System.Net;
using Tesla.Abstractions.Errors;

namespace Tesla.Telemetry.Server;

/// <summary>Validates receiver options at startup.</summary>
public static class TeslaTelemetryServerOptionsValidator
{
    /// <summary>Throws when the options are unsafe or incomplete.</summary>
    public static void Validate(TeslaTelemetryServerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Mode == TeslaTelemetryAuthMode.DirectMtls)
        {
            if (string.IsNullOrWhiteSpace(options.ServerCertificatePath) || string.IsNullOrWhiteSpace(options.ServerCertificateKeyPath))
            {
                throw new TeslaException(TeslaErrorCode.Configuration, false, "DirectMtls requires ServerCertificatePath and ServerCertificateKeyPath.");
            }

            if (options.Port == 8080)
            {
                options.Port = 4443;
            }

            return;
        }

        if (options.Mode == TeslaTelemetryAuthMode.TunnelClientCert && string.IsNullOrWhiteSpace(options.SharedSecret))
        {
            throw new TeslaException(TeslaErrorCode.Configuration, false, "TunnelClientCert requires SharedSecret.");
        }

        if (!IsLoopback(options.ListenAddress) && !options.AllowNonLoopbackBind)
        {
            throw new TeslaException(
                TeslaErrorCode.Configuration,
                false,
                "Tunnel modes must bind to loopback unless AllowNonLoopbackBind is set for a private compose network.");
        }

        if (!IsLoopback(options.ListenAddress) && string.IsNullOrWhiteSpace(options.SharedSecret))
        {
            throw new TeslaException(
                TeslaErrorCode.Configuration,
                false,
                "A non-loopback tunnel bind requires SharedSecret so only the trusted proxy can reach the origin.");
        }
    }

    private static bool IsLoopback(string address) =>
        string.Equals(address, "localhost", StringComparison.OrdinalIgnoreCase) ||
        (IPAddress.TryParse(address, out IPAddress? ip) && IPAddress.IsLoopback(ip));
}
