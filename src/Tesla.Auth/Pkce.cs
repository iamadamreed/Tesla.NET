using System.Security.Cryptography;
using System.Text;

namespace Tesla.Auth;

/// <summary>
/// Creates PKCE verifiers, S256 challenges, and OAuth state values.
/// </summary>
public static class Pkce
{
    /// <summary>
    /// Creates a new PKCE challenge using a cryptographically secure RNG.
    /// </summary>
    /// <returns>The verifier, S256 challenge, and state.</returns>
    public static PkceChallenge Create()
    {
        string verifier = CreateUrlSafeToken(32);
        string challenge = ComputeS256Challenge(verifier);
        string state = CreateUrlSafeToken(16);
        return new PkceChallenge(verifier, challenge, state);
    }

    /// <summary>
    /// Computes the S256 code challenge for <paramref name="codeVerifier"/>.
    /// </summary>
    /// <param name="codeVerifier">The PKCE verifier.</param>
    /// <returns>The base64url-encoded SHA-256 challenge.</returns>
    public static string ComputeS256Challenge(string codeVerifier)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codeVerifier);
        byte[] hash = SHA256.HashData(Encoding.ASCII.GetBytes(codeVerifier));
        return Base64UrlEncode(hash);
    }

    /// <summary>
    /// Encodes bytes as unpadded base64url.
    /// </summary>
    /// <param name="data">The bytes to encode.</param>
    /// <returns>The base64url string.</returns>
    public static string Base64UrlEncode(ReadOnlySpan<byte> data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string CreateUrlSafeToken(int byteCount)
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(byteCount);
        return Base64UrlEncode(bytes);
    }
}
