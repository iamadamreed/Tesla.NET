using System.Text.Json;

namespace Tesla.Telemetry.Server;

/// <summary>
/// Appends one decoded record per line: VIN, created_at, and field-to-value pairs.
/// </summary>
public sealed class JsonLinesFileTelemetrySink : ITelemetrySink, IAsyncDisposable
{
    private readonly string _directory;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>Initializes the sink.</summary>
    public JsonLinesFileTelemetrySink(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = directory;
        Directory.CreateDirectory(directory);
    }

    /// <inheritdoc />
    public async Task WriteAsync(TelemetrySinkRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        JsonLinesRecord line = JsonLinesRecord.From(record);
        string json = JsonSerializer.Serialize(line, TelemetryServerJsonContext.Default.JsonLinesRecord);
        string path = Path.Combine(_directory, "telemetry.jsonl");
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await File.AppendAllTextAsync(path, json + Environment.NewLine, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        _gate.Dispose();
        return ValueTask.CompletedTask;
    }
}
