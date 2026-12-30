using System.Collections.Concurrent;
using Tesla.Abstractions.Auth;

namespace Tesla.Auth;

/// <summary>
/// In-memory <see cref="ITokenStore"/> for tests and single-process hosts.
/// </summary>
public sealed class InMemoryTokenStore : ITokenStore
{
    private readonly ConcurrentDictionary<string, TokenSet> _tokens = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public Task<TokenSet?> GetAsync(string accountKey, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountKey);
        cancellationToken.ThrowIfCancellationRequested();
        _tokens.TryGetValue(accountKey, out TokenSet? tokens);
        return Task.FromResult(tokens);
    }

    /// <inheritdoc />
    public Task SetAsync(string accountKey, TokenSet tokens, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountKey);
        ArgumentNullException.ThrowIfNull(tokens);
        cancellationToken.ThrowIfCancellationRequested();
        _tokens[accountKey] = tokens;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task DeleteAsync(string accountKey, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountKey);
        cancellationToken.ThrowIfCancellationRequested();
        _tokens.TryRemove(accountKey, out _);
        return Task.CompletedTask;
    }
}
