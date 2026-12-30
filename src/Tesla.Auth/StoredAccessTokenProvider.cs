using Tesla.Abstractions.Auth;
using Tesla.Abstractions.Errors;
using Tesla.Abstractions.Safety;

namespace Tesla.Auth;

/// <summary>
/// Loads tokens from <see cref="ITokenStore"/> and refreshes them when they are within one minute of expiry.
/// </summary>
public sealed class StoredAccessTokenProvider : IAccessTokenProvider, IDisposable
{
    private readonly ITeslaAuthClient _authClient;
    private readonly ITokenStore _tokenStore;
    private readonly TeslaAuthOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Initializes a new <see cref="StoredAccessTokenProvider"/>.
    /// </summary>
    public StoredAccessTokenProvider(
        ITeslaAuthClient authClient,
        ITokenStore tokenStore,
        TeslaAuthOptions options,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(authClient);
        ArgumentNullException.ThrowIfNull(tokenStore);
        ArgumentNullException.ThrowIfNull(options);
        _authClient = authClient;
        _tokenStore = tokenStore;
        _options = options;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            TokenSet? tokens = await _tokenStore.GetAsync(_options.AccountKey, cancellationToken).ConfigureAwait(false);
            if (tokens is null)
            {
                throw new TeslaAuthenticationException($"No tokens are stored for account '{_options.AccountKey}'.");
            }

            if (!tokens.IsExpired(_timeProvider.GetUtcNow(), TeslaSafety.TokenRefreshSkew))
            {
                return tokens.AccessToken;
            }

            if (string.IsNullOrWhiteSpace(tokens.RefreshToken))
            {
                throw new TeslaAuthenticationException("The stored access token is expired and no refresh token is available.");
            }

            TokenSet refreshed = await _authClient.RefreshAsync(tokens.RefreshToken, cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(refreshed.RefreshToken))
            {
                refreshed.RefreshToken = tokens.RefreshToken;
            }

            await _tokenStore.SetAsync(_options.AccountKey, refreshed, cancellationToken).ConfigureAwait(false);
            return refreshed.AccessToken;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _gate.Dispose();
}
