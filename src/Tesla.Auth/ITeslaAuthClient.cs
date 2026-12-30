using Tesla.Abstractions.Auth;

namespace Tesla.Auth;

/// <summary>
/// Tesla OAuth client for third-party and partner tokens.
/// </summary>
public interface ITeslaAuthClient
{
    /// <summary>
    /// Builds the browser authorization URL, including PKCE S256 parameters.
    /// </summary>
    /// <param name="pkce">The PKCE challenge created by <see cref="Pkce.Create"/>.</param>
    /// <param name="options">Optional authorize flags.</param>
    /// <returns>The absolute authorization URL.</returns>
    Uri CreateAuthorizationUrl(PkceChallenge pkce, AuthorizationRequestOptions? options = null);

    /// <summary>
    /// Exchanges an authorization code for tokens using PKCE.
    /// </summary>
    /// <param name="code">The <c>code</c> query parameter from the redirect.</param>
    /// <param name="codeVerifier">The PKCE verifier that matches the authorize challenge.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The token set.</returns>
    Task<TokenSet> ExchangeAuthorizationCodeAsync(string code, string codeVerifier, CancellationToken cancellationToken = default);

    /// <summary>
    /// Refreshes an access token. Tesla refresh tokens are single-use; persist the new refresh token.
    /// </summary>
    /// <param name="refreshToken">The current refresh token.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The new token set.</returns>
    Task<TokenSet> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);

    /// <summary>
    /// Requests a partner token using the client-credentials grant. Required for partner register and public_key.
    /// </summary>
    /// <param name="scopes">Optional partner scopes.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The partner token set.</returns>
    Task<TokenSet> GetPartnerTokenAsync(IEnumerable<string>? scopes = null, CancellationToken cancellationToken = default);
}
