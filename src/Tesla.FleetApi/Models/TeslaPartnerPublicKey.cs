using System.Security.Cryptography;
using Tesla.Abstractions.Errors;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Converts Tesla partner public keys between the live hex form and PEM/SPKI.
/// </summary>
public static class TeslaPartnerPublicKey
{
    /// <summary>
    /// Converts an uncompressed P-256 point encoded as hex into a SubjectPublicKeyInfo PEM.
    /// </summary>
    /// <param name="hexUncompressedPoint">Hex text for the uncompressed point, typically starting with <c>04</c>.</param>
    /// <returns>A PEM block that can be compared with a hosted <c>public-key.pem</c>.</returns>
    public static string ToSubjectPublicKeyInfoPem(string hexUncompressedPoint)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hexUncompressedPoint);
        byte[] point;
        try
        {
            point = Convert.FromHexString(hexUncompressedPoint.Trim());
        }
        catch (FormatException ex)
        {
            throw new TeslaException(
                TeslaErrorCode.InvalidRequest,
                false,
                "Partner public keys must be a 65-byte uncompressed P-256 point encoded as hex.",
                ex);
        }

        if (point.Length != 65 || point[0] != 0x04)
        {
            throw new TeslaException(
                TeslaErrorCode.InvalidRequest,
                false,
                "Partner public keys must be a 65-byte uncompressed P-256 point encoded as hex.");
        }

        ECParameters parameters = new()
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint
            {
                X = point.AsSpan(1, 32).ToArray(),
                Y = point.AsSpan(33, 32).ToArray(),
            },
        };

        using ECDsa ecdsa = ECDsa.Create(parameters);
        return ecdsa.ExportSubjectPublicKeyInfoPem();
    }
}
