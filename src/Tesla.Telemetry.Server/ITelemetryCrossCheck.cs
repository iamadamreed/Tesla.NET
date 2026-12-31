namespace Tesla.Telemetry.Server;

/// <summary>
/// Optional hook that lets a consumer cross-check a decoded record, for example against the Fleet API.
/// </summary>
public interface ITelemetryCrossCheck
{
    /// <summary>Inspects a record after local sanity checks.</summary>
    /// <param name="record">The decoded record.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Additional anomaly messages to attach to the sink record.</returns>
    Task<IReadOnlyList<string>> CheckAsync(TelemetrySinkRecord record, CancellationToken cancellationToken = default);
}
