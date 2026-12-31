using System.Security.Cryptography.X509Certificates;
using Tesla.Abstractions.Errors;

namespace Tesla.Telemetry.Server;

/// <summary>
/// Parses RFC 9440 <c>Client-Cert</c> and <c>Client-Cert-Chain</c> header values.
/// </summary>
public static class Rfc9440CertificateParser
{
    /// <summary>Parses a leaf certificate from an RFC 9440 byte-sequence header.</summary>
    public static X509Certificate2 ParseLeaf(string headerValue)
    {
        IReadOnlyList<X509Certificate2> certificates = ParseList(headerValue);
        if (certificates.Count == 0)
        {
            throw new TeslaException(TeslaErrorCode.Unauthorized, false, "Client-Cert header did not contain a certificate.");
        }

        return certificates[0];
    }

    /// <summary>Parses a chain of certificates from an RFC 9440 list header.</summary>
    public static IReadOnlyList<X509Certificate2> ParseList(string headerValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(headerValue);
        List<X509Certificate2> certificates = [];
        foreach (string part in SplitByteSequences(headerValue))
        {
            certificates.Add(X509CertificateLoader.LoadCertificate(Convert.FromBase64String(part)));
        }

        return certificates;
    }

    /// <summary>Parses Cloudflare Access <c>Cf-Client-Cert-Der-Base64</c>.</summary>
    public static X509Certificate2 ParseAccessDerBase64(string headerValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(headerValue);
        return X509CertificateLoader.LoadCertificate(Convert.FromBase64String(headerValue.Trim()));
    }

    private static List<string> SplitByteSequences(string headerValue)
    {
        List<string> values = [];
        int index = 0;
        while (index < headerValue.Length)
        {
            int start = headerValue.IndexOf(':', index);
            if (start < 0)
            {
                break;
            }

            int end = headerValue.IndexOf(':', start + 1);
            if (end < 0)
            {
                throw new TeslaException(TeslaErrorCode.InvalidRequest, false, "RFC 9440 certificate header is malformed.");
            }

            values.Add(headerValue[(start + 1)..end]);
            index = end + 1;
        }

        return values;
    }
}
