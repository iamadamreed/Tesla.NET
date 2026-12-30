using System.Globalization;
using System.Numerics;

namespace Tesla.Telemetry.Crypto;

/// <summary>
/// Minimal NIST P-256 affine arithmetic used by Tesla Schnorr signatures.
/// </summary>
internal static class NistP256
{
    internal static readonly BigInteger P = ParseHex("FFFFFFFF00000001000000000000000000000000FFFFFFFFFFFFFFFFFFFFFFFF");
    internal static readonly BigInteger A = P - 3;
    internal static readonly BigInteger B = ParseHex("5AC635D8AA3A93E7B3EBBD55769886BC651D06B0CC53B0F63BCE3C3E27D2604B");
    internal static readonly BigInteger N = ParseHex("FFFFFFFF00000000FFFFFFFFFFFFFFFFBCE6FAADA7179E84F3B9CAC2FC632551");
    internal static readonly BigInteger Gx = ParseHex("6B17D1F2E12C4247F8BCE6E563A440F277037D812DEB33A0F4A13945D898C296");
    internal static readonly BigInteger Gy = ParseHex("4FE342E2FE1A7F9B8EE7EB4A7C0F9E162BCE33576B315ECECBB6406837BF51F5");

    internal readonly record struct Point(BigInteger X, BigInteger Y, bool IsInfinity)
    {
        public static Point Infinity { get; } = new(BigInteger.Zero, BigInteger.Zero, true);
    }

    internal static Point Generator { get; } = new(Gx, Gy, false);

    internal static bool IsOnCurve(Point point)
    {
        if (point.IsInfinity)
        {
            return true;
        }

        if (point.X < 0 || point.X >= P || point.Y < 0 || point.Y >= P)
        {
            return false;
        }

        BigInteger left = Mod(point.Y * point.Y);
        BigInteger right = Mod((point.X * point.X * point.X) + (A * point.X) + B);
        return left == right;
    }

    internal static Point Add(Point left, Point right)
    {
        if (left.IsInfinity)
        {
            return right;
        }

        if (right.IsInfinity)
        {
            return left;
        }

        if (left.X == right.X)
        {
            if (Mod(left.Y + right.Y) == 0)
            {
                return Point.Infinity;
            }

            return Double(left);
        }

        BigInteger slope = Mod((right.Y - left.Y) * ModInverse(right.X - left.X, P));
        BigInteger x = Mod((slope * slope) - left.X - right.X);
        BigInteger y = Mod((slope * (left.X - x)) - left.Y);
        return new Point(x, y, false);
    }

    internal static Point Double(Point point)
    {
        if (point.IsInfinity || point.Y == 0)
        {
            return Point.Infinity;
        }

        BigInteger slope = Mod(((3 * point.X * point.X) + A) * ModInverse(2 * point.Y, P));
        BigInteger x = Mod((slope * slope) - (2 * point.X));
        BigInteger y = Mod((slope * (point.X - x)) - point.Y);
        return new Point(x, y, false);
    }

    internal static Point Multiply(Point point, BigInteger scalar)
    {
        scalar = Mod(scalar, N);
        Point result = Point.Infinity;
        Point addend = point;
        while (scalar > 0)
        {
            if (!scalar.IsEven)
            {
                result = Add(result, addend);
            }

            addend = Double(addend);
            scalar >>= 1;
        }

        return result;
    }

    internal static Point MultiplyGenerator(BigInteger scalar) => Multiply(Generator, scalar);

    internal static byte[] EncodeUncompressed(Point point)
    {
        if (point.IsInfinity)
        {
            throw new InvalidOperationException("Cannot encode the point at infinity.");
        }

        byte[] encoded = new byte[65];
        encoded[0] = 0x04;
        WriteFixed(point.X, encoded.AsSpan(1, 32));
        WriteFixed(point.Y, encoded.AsSpan(33, 32));
        return encoded;
    }

    internal static Point DecodeUncompressed(ReadOnlySpan<byte> data)
    {
        if (data.Length != 65 || data[0] != 0x04)
        {
            throw new ArgumentException("Expected an uncompressed P-256 point.", nameof(data));
        }

        Point point = new(ReadUnsigned(data.Slice(1, 32)), ReadUnsigned(data.Slice(33, 32)), false);
        if (!IsOnCurve(point))
        {
            throw new ArgumentException("Point is not on the NIST P-256 curve.", nameof(data));
        }

        return point;
    }

    internal static byte[] ToFixed32(BigInteger value)
    {
        byte[] buffer = new byte[32];
        WriteFixed(Mod(value, N), buffer);
        return buffer;
    }

    internal static BigInteger ReadUnsigned(ReadOnlySpan<byte> data) => new(data, isUnsigned: true, isBigEndian: true);

    private static BigInteger ParseHex(string hex) =>
        new(Convert.FromHexString(hex), isUnsigned: true, isBigEndian: true);

    internal static BigInteger Mod(BigInteger value) => Mod(value, P);

    internal static BigInteger Mod(BigInteger value, BigInteger modulus)
    {
        BigInteger result = value % modulus;
        return result.Sign < 0 ? result + modulus : result;
    }

    internal static BigInteger ModInverse(BigInteger value, BigInteger modulus)
    {
        BigInteger a = Mod(value, modulus);
        BigInteger t = 0;
        BigInteger newT = 1;
        BigInteger r = modulus;
        BigInteger newR = a;
        while (newR != 0)
        {
            BigInteger quotient = r / newR;
            (t, newT) = (newT, t - (quotient * newT));
            (r, newR) = (newR, r - (quotient * newR));
        }

        if (r > 1)
        {
            throw new InvalidOperationException("Value is not invertible.");
        }

        return t.Sign < 0 ? t + modulus : t;
    }

    private static void WriteFixed(BigInteger value, Span<byte> destination)
    {
        destination.Clear();
        byte[] raw = value.ToByteArray(isUnsigned: true, isBigEndian: true);
        raw.CopyTo(destination[(destination.Length - raw.Length)..]);
    }
}
