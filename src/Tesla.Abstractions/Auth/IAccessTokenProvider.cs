namespace Tesla.Abstractions.Auth;

/// <summary>
/// Supplies a valid bearer token for Fleet API calls, refreshing when needed.
/// </summary>
public interface IAccessTokenProvider
{
    /// <summary>
    /// Returns a non-expired access token.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The access token string.</returns>
    Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default);
}
