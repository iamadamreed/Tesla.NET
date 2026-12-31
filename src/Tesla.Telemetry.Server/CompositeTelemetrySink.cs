namespace Tesla.Telemetry.Server;

/// <summary>Fans a record out to every registered sink.</summary>
internal sealed class CompositeTelemetrySink : ITelemetrySink
{
    private readonly ITelemetrySink[] _sinks;

    public CompositeTelemetrySink(IEnumerable<ITelemetrySink> sinks)
    {
        _sinks = [.. sinks];
    }

    public async Task WriteAsync(TelemetrySinkRecord record, CancellationToken cancellationToken = default)
    {
        foreach (ITelemetrySink sink in _sinks)
        {
            await sink.WriteAsync(record, cancellationToken).ConfigureAwait(false);
        }
    }
}
