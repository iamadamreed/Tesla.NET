namespace Tesla.Telemetry.Server;

/// <summary>
/// Receives raw Fleet Telemetry WebSocket frames.
/// </summary>
public interface ITelemetryRawFrameSink
{
    /// <summary>Writes one received binary frame.</summary>
    /// <param name="frame">The captured frame and envelope metadata.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task WriteRawFrameAsync(TelemetryRawFrame frame, CancellationToken cancellationToken = default);
}
