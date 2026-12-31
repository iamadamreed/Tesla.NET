using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Tesla.Telemetry.Server.Tests;

internal static class CertificateFactory
{
    public const string SampleVin = "5YJ3E1EA0KF000001";

    public static IssuedCertificate CreateCertificateAuthority(string commonName = "Tesla Issuing CA")
    {
        RSA key = RSA.Create(2048);
        CertificateRequest request = new($"CN={commonName}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        DateTimeOffset now = DateTimeOffset.UtcNow;
        X509Certificate2 certificate = request.CreateSelfSigned(now.AddDays(-30), now.AddYears(5));
        return new IssuedCertificate(certificate, key);
    }

    public static IssuedCertificate CreateVehicleCertificate(
        IssuedCertificate issuer,
        string vin = SampleVin,
        DateTimeOffset? notBefore = null,
        DateTimeOffset? notAfter = null,
        bool clientAuth = true,
        bool digitalSignature = true)
    {
        RSA key = RSA.Create(2048);
        CertificateRequest request = new($"CN={vin}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        if (digitalSignature)
        {
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        }
        else
        {
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyEncipherment, true));
        }

        if (clientAuth)
        {
            request.CertificateExtensions.Add(
                new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.2")], false));
        }
        else
        {
            request.CertificateExtensions.Add(
                new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], false));
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        byte[] serial = RandomNumberGenerator.GetBytes(8);
        X509Certificate2 issued = request.Create(
            issuer.Certificate,
            notBefore ?? now.AddDays(-1),
            notAfter ?? now.AddYears(1),
            serial);
        return new IssuedCertificate(issued.CopyWithPrivateKey(key), key);
    }

    public static IssuedCertificate CreateServerCertificate()
    {
        RSA key = RSA.Create(2048);
        CertificateRequest request = new("CN=telemetry.example.com", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], false));
        SubjectAlternativeNameBuilder san = new();
        san.AddDnsName("localhost");
        san.AddDnsName("telemetry.example.com");
        san.AddIpAddress(IPAddress.Loopback);
        request.CertificateExtensions.Add(san.Build());
        DateTimeOffset now = DateTimeOffset.UtcNow;
        X509Certificate2 certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddYears(1));
        return new IssuedCertificate(certificate, key);
    }

    public static X509Certificate2 LoadForTls(IssuedCertificate issued)
    {
        X509KeyStorageFlags flags = OperatingSystem.IsWindows()
            ? X509KeyStorageFlags.Exportable | X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet
            : X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet;
        return X509CertificateLoader.LoadPkcs12(issued.Certificate.Export(X509ContentType.Pkcs12), password: null, flags);
    }

    public static string ToRfc9440(X509Certificate2 certificate) =>
        ":" + Convert.ToBase64String(certificate.RawData) + ":";

    public static void WritePem(IssuedCertificate issued, string certificatePath, string keyPath)
    {
        File.WriteAllText(certificatePath, issued.Certificate.ExportCertificatePem());
        File.WriteAllText(keyPath, issued.Key.ExportPkcs8PrivateKeyPem());
    }

    public static void WriteCaBundle(IssuedCertificate authority, string path) =>
        File.WriteAllText(path, authority.Certificate.ExportCertificatePem());
}
