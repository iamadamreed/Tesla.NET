using System.Reflection;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Tesla.Telemetry.Server;

/// <summary>
/// Loads Tesla vehicle CA certificates vendored from teslamotors/fleet-telemetry.
/// </summary>
public static class TeslaVehicleCertificateBundle
{
    /// <summary>Loads the vendored production CA bundle.</summary>
    public static IReadOnlyList<X509Certificate2> LoadProduction() => LoadEmbedded("Tesla.Telemetry.Server.Ca.prod_ca.crt");

    /// <summary>Loads the vendored engineering CA bundle.</summary>
    public static IReadOnlyList<X509Certificate2> LoadEngineering() => LoadEmbedded("Tesla.Telemetry.Server.Ca.eng_ca.crt");

    /// <summary>Loads a PEM bundle from disk, ignoring non-PEM comment text used by Tesla's published files.</summary>
    public static IReadOnlyList<X509Certificate2> LoadFromFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return ParsePem(File.ReadAllText(path));
    }

    /// <summary>Parses PEM certificates from text that may include OpenSSL comment headers.</summary>
    public static IReadOnlyList<X509Certificate2> ParsePem(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        List<X509Certificate2> certificates = [];
        StringBuilder current = new();
        bool inCert = false;
        foreach (string line in text.Split('\n'))
        {
            string trimmed = line.Trim();
            if (trimmed.StartsWith("-----BEGIN CERTIFICATE-----", StringComparison.Ordinal))
            {
                inCert = true;
                current.Clear();
            }

            if (inCert)
            {
                current.AppendLine(trimmed);
            }

            if (inCert && trimmed.StartsWith("-----END CERTIFICATE-----", StringComparison.Ordinal))
            {
                certificates.Add(X509Certificate2.CreateFromPem(current.ToString()));
                inCert = false;
            }
        }

        return certificates;
    }

    private static List<X509Certificate2> LoadEmbedded(string name)
    {
        Assembly assembly = typeof(TeslaVehicleCertificateBundle).Assembly;
        using Stream stream = assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Embedded CA bundle '{name}' was not found.");
        using StreamReader reader = new(stream);
        return [.. ParsePem(reader.ReadToEnd())];
    }
}
