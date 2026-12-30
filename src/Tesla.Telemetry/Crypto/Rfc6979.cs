using System.Numerics;
using System.Security.Cryptography;

namespace Tesla.Telemetry.Crypto;

/// <summary>
/// RFC 6979 deterministic nonce generation for P-256 / SHA-256, matching teslamotors/vehicle-command.
/// </summary>
internal static class Rfc6979
{
    internal static byte[] DeterministicNonce(ReadOnlySpan<byte> scalar, ReadOnlySpan<byte> messageHash)
    {
        byte[] k = new byte[32];
        byte[] v = new byte[32];
        Array.Fill(v, (byte)0x01);

        byte[] h1 = NistP256.ToFixed32(NistP256.Mod(NistP256.ReadUnsigned(messageHash), NistP256.N));
        byte[] scalarBytes = scalar.ToArray();

        k = Hmac(k, Concat(v, [0x00], scalarBytes, h1));
        v = Hmac(k, v);
        k = Hmac(k, Concat(v, [0x01], scalarBytes, h1));
        v = Hmac(k, v);

        while (true)
        {
            v = Hmac(k, v);
            BigInteger nonce = NistP256.ReadUnsigned(v);
            if (nonce > 0 && nonce < NistP256.N)
            {
                return v;
            }

            k = Hmac(k, Concat(v, [0x00]));
            v = Hmac(k, v);
        }
    }

    private static byte[] Hmac(byte[] key, byte[] data)
    {
        using HMACSHA256 hmac = new(key);
        return hmac.ComputeHash(data);
    }

    private static byte[] Concat(params byte[][] parts)
    {
        int length = parts.Sum(static p => p.Length);
        byte[] buffer = new byte[length];
        int offset = 0;
        foreach (byte[] part in parts)
        {
            part.CopyTo(buffer, offset);
            offset += part.Length;
        }

        return buffer;
    }
}
