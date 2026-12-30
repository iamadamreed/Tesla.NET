namespace Tesla.Auth;

/// <summary>
/// PKCE values for the authorization-code flow (RFC 7636, S256).
/// </summary>
/// <param name="CodeVerifier">The high-entropy code verifier.</param>
/// <param name="CodeChallenge">The S256 code challenge.</param>
/// <param name="State">The CSRF state value.</param>
public sealed record PkceChallenge(string CodeVerifier, string CodeChallenge, string State);
