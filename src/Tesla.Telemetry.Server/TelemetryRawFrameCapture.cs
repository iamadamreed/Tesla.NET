using System.Text.Json;

namespace Tesla.Telemetry.Server;

/// <summary>
/// Appends each received binary frame as JSON Lines: timestamp plus base64.
/// </summary>
internal sealed class TelemetryRawFrameCapture : IAsyncDisposable
{
    private readonly string _path;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public TelemetryRawFrameCapture(string directory, TimeProvider timeProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ArgumentNullException.ThrowIfNull(timeProvider);
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "raw-frames.jsonl");
        _timeProvider = timeProvider;
    }

    public async Task WriteAsync(byte[] frame, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(frame);
        RawFrameCaptureRecord record = new()
        {
            ReceivedAt = _timeProvider.GetUtcNow().ToString("O"),
            FrameBase64 = Convert.ToBase64String(frame),
        };
        string json = JsonSerializer.Serialize(record, TelemetryServerJsonContext.Default.RawFrameCaptureRecord);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await File.AppendAllTextAsync(_path, json + Environment.NewLine, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public ValueTask DisposeAsync()
    {
        _gate.Dispose();
        return ValueTask.CompletedTask;
    }
}
