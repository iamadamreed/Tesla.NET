using System.Security.Cryptography.X509Certificates;
using Tesla.Abstractions.Errors;

namespace Tesla.Telemetry.Server;

/// <summary>
/// Validates a vehicle client certificate against Tesla's published CA bundle.
/// </summary>
/// <remarks>
/// Chain building follows teslamotors/fleet-telemetry <c>config.ExtractServiceTLSConfig</c>
/// (<c>tls.RequireAndVerifyClientCert</c>). Go's TLS stack verifies the client certificate for
/// <c>ExtKeyUsageClientAuth</c> and rejects expired certificates. This validator also rejects
/// certificates whose key-usage extension is present and lacks digital signature.
/// </remarks>
public sealed class VehicleCertificateValidator
{
    private readonly IReadOnlyList<X509Certificate2> _bundle;
    private readonly TimeProvider _timeProvider;

    /// <summary>Initializes a validator.</summary>
    public VehicleCertificateValidator(IReadOnlyList<X509Certificate2> bundle, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _bundle = bundle;
        _timeProvider = timeProvider;
    }

    /// <summary>Validates the leaf and optional intermediates, then extracts identity.</summary>
    public VehicleIdentity Validate(X509Certificate2 leaf, IReadOnlyList<X509Certificate2>? intermediates = null)
    {
        ArgumentNullException.ThrowIfNull(leaf);
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        EnsureCurrentlyValid(leaf, now, "vehicle certificate");
        EnsureClientAuth(leaf);
        EnsureDigitalSignature(leaf);

        using X509Chain chain = new();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.VerificationTime = now;

        foreach (X509Certificate2 certificate in _bundle)
        {
            if (string.Equals(certificate.Subject, certificate.Issuer, StringComparison.Ordinal))
            {
                chain.ChainPolicy.CustomTrustStore.Add(certificate);
            }
            else
            {
                chain.ChainPolicy.ExtraStore.Add(certificate);
            }
        }

        if (intermediates is not null)
        {
            foreach (X509Certificate2 intermediate in intermediates)
            {
                chain.ChainPolicy.ExtraStore.Add(intermediate);
            }
        }

        if (!chain.Build(leaf))
        {
            string status = string.Join("; ", chain.ChainStatus.Select(static s => s.StatusInformation.Trim()));
            throw new TeslaException(TeslaErrorCode.Unauthorized, false, "vehicle certificate chain validation failed: " + status);
        }

        foreach (X509ChainElement element in chain.ChainElements)
        {
            EnsureCurrentlyValid(element.Certificate, now, element.Certificate.Subject);
        }

        return VehicleIdentity.FromCertificate(leaf);
    }

    private static void EnsureCurrentlyValid(X509Certificate2 certificate, DateTime now, string label)
    {
        if (now < certificate.NotBefore.ToUniversalTime() || now > certificate.NotAfter.ToUniversalTime())
        {
            throw new TeslaException(TeslaErrorCode.Unauthorized, false, label + " is expired or not yet valid.");
        }
    }

    private static void EnsureClientAuth(X509Certificate2 certificate)
    {
        X509EnhancedKeyUsageExtension? eku = certificate.Extensions.OfType<X509EnhancedKeyUsageExtension>().FirstOrDefault();
        if (eku is null)
        {
            return;
        }

        bool clientAuth = false;
        foreach (System.Security.Cryptography.Oid oid in eku.EnhancedKeyUsages)
        {
            if (oid.Value is "1.3.6.1.5.5.7.3.2" or "2.5.29.37.0")
            {
                clientAuth = true;
                break;
            }
        }

        // Tesla vehicle certificates often carry private Tesla EKUs rather than the standard ClientAuth OID.
        // fleet-telemetry identity.go reads those OIDs from UnknownExtKeyUsage. Accept either form.
        if (!clientAuth)
        {
            foreach (System.Security.Cryptography.Oid oid in eku.EnhancedKeyUsages)
            {
                if (oid.Value is not null && oid.Value.StartsWith("1.3.6.1.4.1.49279.", StringComparison.Ordinal))
                {
                    clientAuth = true;
                    break;
                }
            }
        }

        if (!clientAuth)
        {
            throw new TeslaException(TeslaErrorCode.Unauthorized, false, "vehicle certificate is missing client-auth key usage.");
        }
    }

    private static void EnsureDigitalSignature(X509Certificate2 certificate)
    {
        X509KeyUsageExtension? usage = certificate.Extensions.OfType<X509KeyUsageExtension>().FirstOrDefault();
        if (usage is null)
        {
            return;
        }

        if (!usage.KeyUsages.HasFlag(X509KeyUsageFlags.DigitalSignature))
        {
            throw new TeslaException(TeslaErrorCode.Unauthorized, false, "vehicle certificate key usage does not include digital signature.");
        }
    }
}
