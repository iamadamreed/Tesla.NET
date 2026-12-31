using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Tesla.Telemetry.Server.Tests;

internal sealed class IssuedCertificate : IDisposable
{
    public IssuedCertificate(X509Certificate2 certificate, RSA key)
    {
        Certificate = certificate;
        Key = key;
    }

    public X509Certificate2 Certificate { get; }

    public RSA Key { get; }

    public void Dispose()
    {
        Certificate.Dispose();
        Key.Dispose();
    }
}
