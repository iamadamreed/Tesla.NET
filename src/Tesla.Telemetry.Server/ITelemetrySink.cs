namespace Tesla.Telemetry.Server;

/// <summary>
/// Receives decoded Fleet Telemetry records.
/// </summary>
public interface ITelemetrySink
{
    /// <summary>Writes one decoded record.</summary>
    /// <param name="record">The decoded record.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task WriteAsync(TelemetrySinkRecord record, CancellationToken cancellationToken = default);
}
