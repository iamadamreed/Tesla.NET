namespace Tesla.Abstractions.Auth;

/// <summary>
/// Persists OAuth token sets. Implementations must never log token values.
/// </summary>
public interface ITokenStore
{
    /// <summary>
    /// Loads the token set for <paramref name="accountKey"/>, or <see langword="null"/> when none is stored.
    /// </summary>
    /// <param name="accountKey">The application-defined account key.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The stored token set, if any.</returns>
    Task<TokenSet?> GetAsync(string accountKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the token set for <paramref name="accountKey"/>.
    /// </summary>
    /// <param name="accountKey">The application-defined account key.</param>
    /// <param name="tokens">The token set to persist.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the tokens are stored.</returns>
    Task SetAsync(string accountKey, TokenSet tokens, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes any stored tokens for <paramref name="accountKey"/>.
    /// </summary>
    /// <param name="accountKey">The application-defined account key.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the tokens are removed.</returns>
    Task DeleteAsync(string accountKey, CancellationToken cancellationToken = default);
}
