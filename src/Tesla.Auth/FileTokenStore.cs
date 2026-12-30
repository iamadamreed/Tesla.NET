using System.Text.Json;
using Tesla.Abstractions.Auth;

namespace Tesla.Auth;

/// <summary>
/// File-backed <see cref="ITokenStore"/>. The file is created with owner-only permissions on Unix.
/// </summary>
public sealed class FileTokenStore : ITokenStore, IDisposable
{
    private readonly string _path;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Initializes a new <see cref="FileTokenStore"/>.
    /// </summary>
    /// <param name="path">The JSON file path. The directory is created if needed.</param>
    public FileTokenStore(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
    }

    /// <inheritdoc />
    public async Task<TokenSet?> GetAsync(string accountKey, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountKey);
        Dictionary<string, TokenSet> all = await ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return all.TryGetValue(accountKey, out TokenSet? tokens) ? tokens : null;
    }

    /// <inheritdoc />
    public async Task SetAsync(string accountKey, TokenSet tokens, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountKey);
        ArgumentNullException.ThrowIfNull(tokens);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Dictionary<string, TokenSet> all = await ReadAllUnlockedAsync(cancellationToken).ConfigureAwait(false);
            all[accountKey] = tokens;
            await WriteAllUnlockedAsync(all, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string accountKey, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountKey);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Dictionary<string, TokenSet> all = await ReadAllUnlockedAsync(cancellationToken).ConfigureAwait(false);
            all.Remove(accountKey);
            await WriteAllUnlockedAsync(all, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<Dictionary<string, TokenSet>> ReadAllAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadAllUnlockedAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<Dictionary<string, TokenSet>> ReadAllUnlockedAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_path))
        {
            return new Dictionary<string, TokenSet>(StringComparer.Ordinal);
        }

        FileStream stream = File.OpenRead(_path);
        await using (stream.ConfigureAwait(false))
        {
            Dictionary<string, TokenSet>? data = await JsonSerializer.DeserializeAsync(
                stream,
                FileTokenStoreJsonContext.Default.DictionaryStringTokenSet,
                cancellationToken).ConfigureAwait(false);
            return data ?? new Dictionary<string, TokenSet>(StringComparer.Ordinal);
        }
    }

    private async Task WriteAllUnlockedAsync(Dictionary<string, TokenSet> data, CancellationToken cancellationToken)
    {
        string? directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = _path + ".tmp";
        FileStream stream = File.Create(tempPath);
        await using (stream.ConfigureAwait(false))
        {
            await JsonSerializer.SerializeAsync(
                stream,
                data,
                FileTokenStoreJsonContext.Default.DictionaryStringTokenSet,
                cancellationToken).ConfigureAwait(false);
        }

        File.Move(tempPath, _path, overwrite: true);
        TryRestrictPermissions(_path);
    }

    /// <inheritdoc />
    public void Dispose() => _gate.Dispose();

    private static void TryRestrictPermissions(string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }
}
