using System.Numerics;
using System.Security.Cryptography;
using Tesla.Abstractions.Errors;

namespace Tesla.Telemetry.Crypto;

/// <summary>
/// Tesla Schnorr signatures over NIST P-256 and SHA-256 (<c>Tesla.SS256</c>).
/// </summary>
/// <remarks>
/// Ported from teslamotors/vehicle-command <c>internal/schnorr</c>. Untested against a real vehicle.
/// </remarks>
public static class TeslaSchnorr
{
    /// <summary>Uncompressed public key length.</summary>
    public const int PublicKeyLength = 65;

    /// <summary>Schnorr signature length: 32-byte X, 32-byte Y, 32-byte r.</summary>
    public const int SignatureLength = 96;

    /// <summary>
    /// Signs <paramref name="message"/> with the 32-byte private scalar.
    /// </summary>
    public static byte[] Sign(ReadOnlySpan<byte> privateScalar, ReadOnlySpan<byte> message)
    {
        if (privateScalar.Length != 32)
        {
            throw new ArgumentException("Private scalar must be 32 bytes.", nameof(privateScalar));
        }

        byte[] digest = SHA256.HashData(message);
        byte[] nonceBytes = Rfc6979.DeterministicNonce(privateScalar, digest);
        BigInteger nonce = NistP256.ReadUnsigned(nonceBytes);
        NistP256.Point publicNonce = NistP256.MultiplyGenerator(nonce);
        byte[] publicNonceUncompressed = NistP256.EncodeUncompressed(publicNonce);
        byte[] publicKey = NistP256.EncodeUncompressed(NistP256.MultiplyGenerator(NistP256.ReadUnsigned(privateScalar)));

        BigInteger challenge = NistP256.Mod(NistP256.ReadUnsigned(Challenge(publicNonceUncompressed, publicKey, message)), NistP256.N);
        BigInteger r = NistP256.Mod(nonce - (NistP256.ReadUnsigned(privateScalar) * challenge), NistP256.N);

        byte[] signature = new byte[SignatureLength];
        publicNonceUncompressed.AsSpan(1).CopyTo(signature);
        NistP256.ToFixed32(r).CopyTo(signature.AsSpan(64));
        return signature;
    }

    /// <summary>
    /// Verifies a Tesla Schnorr signature.
    /// </summary>
    public static bool Verify(ReadOnlySpan<byte> publicKey, ReadOnlySpan<byte> message, ReadOnlySpan<byte> signature)
    {
        if (publicKey.Length != PublicKeyLength || signature.Length != SignatureLength)
        {
            return false;
        }

        try
        {
            NistP256.Point sender = NistP256.DecodeUncompressed(publicKey);
            NistP256.Point noncePoint = new(
                NistP256.ReadUnsigned(signature[..32]),
                NistP256.ReadUnsigned(signature.Slice(32, 32)),
                false);
            if (!NistP256.IsOnCurve(noncePoint))
            {
                return false;
            }

            byte[] nonceUncompressed = new byte[65];
            nonceUncompressed[0] = 0x04;
            signature[..64].CopyTo(nonceUncompressed.AsSpan(1));
            BigInteger challenge = NistP256.Mod(NistP256.ReadUnsigned(Challenge(nonceUncompressed, publicKey, message)), NistP256.N);
            BigInteger r = NistP256.ReadUnsigned(signature[64..]);
            NistP256.Point check = NistP256.Add(NistP256.Multiply(sender, challenge), NistP256.MultiplyGenerator(r));
            return !check.IsInfinity && check.X == noncePoint.X && check.Y == noncePoint.Y;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (TeslaException)
        {
            return false;
        }
    }

    private static byte[] Challenge(ReadOnlySpan<byte> publicNonce, ReadOnlySpan<byte> senderPublic, ReadOnlySpan<byte> message)
    {
        byte[] generator = NistP256.EncodeUncompressed(NistP256.Generator);
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        WriteLengthValue(hash, generator);
        WriteLengthValue(hash, publicNonce);
        WriteLengthValue(hash, senderPublic);
        WriteLengthValue(hash, message);
        return hash.GetHashAndReset();
    }

    private static void WriteLengthValue(IncrementalHash hash, ReadOnlySpan<byte> value)
    {
        Span<byte> length = stackalloc byte[4];
        int size = value.Length;
        length[0] = (byte)(size >> 24);
        length[1] = (byte)(size >> 16);
        length[2] = (byte)(size >> 8);
        length[3] = (byte)size;
        hash.AppendData(length);
        hash.AppendData(value);
    }
}
