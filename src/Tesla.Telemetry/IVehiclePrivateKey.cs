namespace Tesla.Telemetry;

/// <summary>
/// NIST P-256 private key used to sign a Fleet Telemetry configuration.
/// </summary>
public interface IVehiclePrivateKey : IDisposable
{
    /// <summary>Gets the uncompressed public key bytes (65 bytes, 0x04 prefix).</summary>
    byte[] ExportPublicKey();

    /// <summary>Creates a Tesla.SS256 Schnorr signature over <paramref name="message"/>.</summary>
    byte[] SignSchnorr(ReadOnlySpan<byte> message);
}
