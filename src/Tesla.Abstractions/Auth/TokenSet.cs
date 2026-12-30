namespace Tesla.Abstractions.Auth;

/// <summary>
/// An OAuth token set returned by Tesla's token endpoint.
/// </summary>
public sealed class TokenSet
{
    /// <summary>
    /// Gets or sets the bearer access token.
    /// </summary>
    public required string AccessToken { get; set; }

    /// <summary>
    /// Gets or sets the refresh token when <c>offline_access</c> was granted.
    /// Refresh tokens are single-use and expire after three months.
    /// </summary>
    public string? RefreshToken { get; set; }

    /// <summary>
    /// Gets or sets the token type, typically <c>Bearer</c>.
    /// </summary>
    public string TokenType { get; set; } = "Bearer";

    /// <summary>
    /// Gets or sets the access-token lifetime in seconds.
    /// </summary>
    public int ExpiresIn { get; set; }

    /// <summary>
    /// Gets or sets the UTC instant at which the access token expires.
    /// </summary>
    public DateTimeOffset ExpiresAtUtc { get; set; }

    /// <summary>
    /// Gets or sets the granted scopes when Tesla returns them.
    /// </summary>
    public string? Scope { get; set; }

    /// <summary>
    /// Gets or sets the optional ID token.
    /// </summary>
    public string? IdToken { get; set; }

    /// <summary>
    /// Returns whether the access token is expired or within <paramref name="skew"/> of expiry.
    /// Tesla recommends renewing tokens that are within one minute of expiration.
    /// </summary>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="skew">The renewal skew. Defaults to one minute.</param>
    /// <returns><see langword="true"/> when the token should be refreshed.</returns>
    public bool IsExpired(DateTimeOffset utcNow, TimeSpan? skew = null)
    {
        TimeSpan effectiveSkew = skew ?? TimeSpan.FromMinutes(1);
        return utcNow + effectiveSkew >= ExpiresAtUtc;
    }
}
