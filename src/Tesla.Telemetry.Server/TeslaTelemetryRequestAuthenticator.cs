using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Tesla.Abstractions.Errors;

namespace Tesla.Telemetry.Server;

/// <summary>Authenticates an incoming telemetry HTTP request.</summary>
internal sealed partial class TeslaTelemetryRequestAuthenticator
{
    private readonly TeslaTelemetryServerOptions _options;
    private readonly VehicleCertificateValidator _validator;
    private readonly ILogger _logger;

    public TeslaTelemetryRequestAuthenticator(
        TeslaTelemetryServerOptions options,
        VehicleCertificateValidator validator,
        ILogger logger)
    {
        _options = options;
        _validator = validator;
        _logger = logger;
    }

    public bool HasRequiredSharedSecret(HttpContext context) => CheckSharedSecret(context);

    public AuthenticationResult Authenticate(HttpContext context)
    {
        if (!CheckSharedSecret(context))
        {
            return AuthenticationResult.Reject(StatusCodes.Status401Unauthorized, "missing or invalid shared secret");
        }

        X509Certificate2? directCertificate = context.Connection.ClientCertificate;
        return _options.Mode switch
        {
            TeslaTelemetryAuthMode.DirectMtls => AuthenticateDirect(directCertificate),
            TeslaTelemetryAuthMode.TunnelClientCert => AuthenticateTunnelClientCert(context, directCertificate),
            TeslaTelemetryAuthMode.TunnelPayload => AuthenticateTunnelPayload(directCertificate),
            _ => AuthenticationResult.Reject(StatusCodes.Status500InternalServerError, "unknown auth mode"),
        };
    }

    private AuthenticationResult AuthenticateDirect(X509Certificate2? certificate)
    {
        if (certificate is null)
        {
            return AuthenticationResult.Reject(StatusCodes.Status401Unauthorized, "direct mTLS requires a client certificate");
        }

        try
        {
            VehicleIdentity identity = _validator.Validate(certificate);
            return AuthenticationResult.Certificate(identity);
        }
        catch (TeslaException ex)
        {
            return AuthenticationResult.Reject(StatusCodes.Status401Unauthorized, ex.Message);
        }
    }

    private AuthenticationResult AuthenticateTunnelClientCert(HttpContext context, X509Certificate2? directCertificate)
    {
        if (directCertificate is not null)
        {
            LogDirectCertificateInHeaderMode(_logger, "TunnelClientCert");
            return AuthenticationResult.Reject(
                StatusCodes.Status400BadRequest,
                "TunnelClientCert received a direct TLS client certificate. Disable header mode or terminate TLS only at the proxy.");
        }

        X509Certificate2? leaf = null;
        IReadOnlyList<X509Certificate2> chain = [];
        try
        {
            if (!TryReadForwardedCertificate(context, out leaf, out chain))
            {
                if (_options.AllowTunnelPayloadFallback)
                {
                    LogPayloadFallback(_logger);
                    return AuthenticationResult.Payload();
                }

                return AuthenticationResult.Reject(StatusCodes.Status401Unauthorized, "TunnelClientCert requires a forwarded client certificate");
            }

            VehicleIdentity identity = _validator.Validate(leaf!, chain);
            return AuthenticationResult.Certificate(identity);
        }
        catch (Exception ex) when (ex is TeslaException or FormatException or CryptographicException or ArgumentException)
        {
            return AuthenticationResult.Reject(StatusCodes.Status401Unauthorized, ex.Message);
        }
        finally
        {
            leaf?.Dispose();
            foreach (X509Certificate2 certificate in chain)
            {
                certificate.Dispose();
            }
        }
    }

    private AuthenticationResult AuthenticateTunnelPayload(X509Certificate2? directCertificate)
    {
        if (directCertificate is not null)
        {
            LogDirectCertificateInHeaderMode(_logger, "TunnelPayload");
            return AuthenticationResult.Reject(
                StatusCodes.Status400BadRequest,
                "TunnelPayload received a direct TLS client certificate. Disable header mode or terminate TLS only at the proxy.");
        }

        return AuthenticationResult.Payload();
    }

    private bool TryReadForwardedCertificate(
        HttpContext context,
        out X509Certificate2? leaf,
        out IReadOnlyList<X509Certificate2> chain)
    {
        leaf = null;
        chain = [];
        if (context.Request.Headers.TryGetValue(_options.ClientCertificateHeaderName, out Microsoft.Extensions.Primitives.StringValues rfcLeaf) &&
            !string.IsNullOrWhiteSpace(rfcLeaf))
        {
            leaf = Rfc9440CertificateParser.ParseLeaf(rfcLeaf.ToString());
            if (context.Request.Headers.TryGetValue(_options.ClientCertificateChainHeaderName, out Microsoft.Extensions.Primitives.StringValues rfcChain) &&
                !string.IsNullOrWhiteSpace(rfcChain))
            {
                chain = Rfc9440CertificateParser.ParseList(rfcChain.ToString());
            }

            return true;
        }

        if (context.Request.Headers.TryGetValue(_options.AccessClientCertificateHeaderName, out Microsoft.Extensions.Primitives.StringValues access) &&
            !string.IsNullOrWhiteSpace(access))
        {
            leaf = Rfc9440CertificateParser.ParseAccessDerBase64(access.ToString());
            return true;
        }

        return false;
    }

    private bool CheckSharedSecret(HttpContext context)
    {
        bool required = _options.Mode == TeslaTelemetryAuthMode.TunnelClientCert ||
                        !string.IsNullOrEmpty(_options.SharedSecret);
        if (!required)
        {
            return true;
        }

        if (string.IsNullOrEmpty(_options.SharedSecret))
        {
            return false;
        }

        if (!context.Request.Headers.TryGetValue(_options.SharedSecretHeaderName, out Microsoft.Extensions.Primitives.StringValues provided))
        {
            return false;
        }

        byte[] expected = Encoding.UTF8.GetBytes(_options.SharedSecret);
        byte[] actual = Encoding.UTF8.GetBytes(provided.ToString());
        return expected.Length == actual.Length && CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "{Mode} received a direct TLS client certificate. See teslamotors/fleet-telemetry issue 171.")]
    private static partial void LogDirectCertificateInHeaderMode(ILogger logger, string mode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "No forwarded client certificate; falling back to TunnelPayload because AllowTunnelPayloadFallback is enabled.")]
    private static partial void LogPayloadFallback(ILogger logger);
}
