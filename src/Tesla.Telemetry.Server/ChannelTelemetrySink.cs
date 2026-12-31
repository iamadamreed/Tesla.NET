using System.Threading.Channels;

namespace Tesla.Telemetry.Server;

/// <summary>
/// In-memory sink that exposes decoded records as an <see cref="IAsyncEnumerable{T}"/>.
/// </summary>
public sealed class ChannelTelemetrySink : ITelemetrySink
{
    private readonly Channel<TelemetrySinkRecord> _channel = Channel.CreateUnbounded<TelemetrySinkRecord>(
        new UnboundedChannelOptions { SingleReader = false, SingleWriter = false });

    /// <inheritdoc />
    public Task WriteAsync(TelemetrySinkRecord record, CancellationToken cancellationToken = default) =>
        _channel.Writer.WriteAsync(record, cancellationToken).AsTask();

    /// <summary>Reads records until the sink is completed or the token is cancelled.</summary>
    public IAsyncEnumerable<TelemetrySinkRecord> ReadAllAsync(CancellationToken cancellationToken = default) =>
        _channel.Reader.ReadAllAsync(cancellationToken);

    /// <summary>Completes the channel.</summary>
    public void Complete() => _channel.Writer.TryComplete();
}
