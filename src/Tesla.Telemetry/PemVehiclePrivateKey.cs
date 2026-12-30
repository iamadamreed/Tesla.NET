using System.Security.Cryptography;
using Tesla.Telemetry.Crypto;

namespace Tesla.Telemetry;

/// <summary>
/// Loads a secp256r1 private key from PEM (PKCS#8 or SEC1).
/// </summary>
public sealed class PemVehiclePrivateKey : IVehiclePrivateKey
{
    private readonly byte[] _scalar;
    private readonly byte[] _publicKey;
    private bool _disposed;

    private PemVehiclePrivateKey(byte[] scalar, byte[] publicKey)
    {
        _scalar = scalar;
        _publicKey = publicKey;
    }

    /// <summary>
    /// Generates a new prime256v1 key pair.
    /// </summary>
    public static PemVehiclePrivateKey Create()
    {
        using ECDsa ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return FromEcdsa(ecdsa);
    }

    /// <summary>
    /// Loads a private key from PEM text.
    /// </summary>
    public static PemVehiclePrivateKey FromPem(string pem)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pem);
        using ECDsa ecdsa = ECDsa.Create();
        ecdsa.ImportFromPem(pem);
        return FromEcdsa(ecdsa);
    }

    /// <summary>
    /// Loads a private key from a PEM file.
    /// </summary>
    public static PemVehiclePrivateKey FromPemFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return FromPem(File.ReadAllText(path));
    }

    /// <summary>
    /// Exports the public key as a SubjectPublicKeyInfo PEM document suitable for
    /// <c>/.well-known/appspecific/com.tesla.3p.public-key.pem</c>.
    /// </summary>
    public string ExportPublicKeyPem()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        using ECDsa ecdsa = ECDsa.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint
            {
                X = _publicKey.AsSpan(1, 32).ToArray(),
                Y = _publicKey.AsSpan(33, 32).ToArray(),
            },
        });
        return ecdsa.ExportSubjectPublicKeyInfoPem();
    }

    /// <inheritdoc />
    public byte[] ExportPublicKey()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return [.. _publicKey];
    }

    /// <inheritdoc />
    public byte[] SignSchnorr(ReadOnlySpan<byte> message)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return TeslaSchnorr.Sign(_scalar, message);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        CryptographicOperations.ZeroMemory(_scalar);
        _disposed = true;
    }

    private static PemVehiclePrivateKey FromEcdsa(ECDsa ecdsa)
    {
        ECParameters parameters = ecdsa.ExportParameters(includePrivateParameters: true);
        if (parameters.D is null || parameters.Q.X is null || parameters.Q.Y is null)
        {
            throw new CryptographicException("The PEM document did not contain a P-256 private key.");
        }

        byte[] scalar = Pad32(parameters.D);
        byte[] publicKey = new byte[65];
        publicKey[0] = 0x04;
        Pad32(parameters.Q.X).CopyTo(publicKey.AsSpan(1));
        Pad32(parameters.Q.Y).CopyTo(publicKey.AsSpan(33));
        return new PemVehiclePrivateKey(scalar, publicKey);
    }

    private static byte[] Pad32(byte[] value)
    {
        if (value.Length == 32)
        {
            return value;
        }

        byte[] padded = new byte[32];
        value.CopyTo(padded.AsSpan(32 - value.Length));
        return padded;
    }
}
