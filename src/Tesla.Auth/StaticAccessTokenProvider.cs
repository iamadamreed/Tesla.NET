using Tesla.Abstractions.Auth;

namespace Tesla.Auth;

/// <summary>
/// Returns a fixed access token. Useful for tests and short-lived partner-token calls.
/// </summary>
public sealed class StaticAccessTokenProvider : IAccessTokenProvider
{
    private readonly string _accessToken;

    /// <summary>
    /// Initializes a new <see cref="StaticAccessTokenProvider"/>.
    /// </summary>
    /// <param name="accessToken">The bearer token.</param>
    public StaticAccessTokenProvider(string accessToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);
        _accessToken = accessToken;
    }

    /// <inheritdoc />
    public Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_accessToken);
    }
}
