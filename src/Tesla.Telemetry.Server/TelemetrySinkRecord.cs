namespace Tesla.Telemetry.Server;

/// <summary>
/// One decoded telemetry record written to an <see cref="ITelemetrySink"/>.
/// </summary>
public sealed class TelemetrySinkRecord
{
    /// <summary>Gets the VIN.</summary>
    public required string Vin { get; init; }

    /// <summary>Gets the record creation timestamp when present.</summary>
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>Gets the UTC time the receiver accepted the record, when stamped.</summary>
    public DateTimeOffset? ReceivedAt { get; init; }

    /// <summary>Gets the fleet-telemetry topic, for example <c>V</c> or <c>alerts</c>.</summary>
    public required string Kind { get; init; }

    /// <summary>Gets decoded field values.</summary>
    public IReadOnlyDictionary<string, object?> Fields { get; init; } =
        new Dictionary<string, object?>(StringComparer.Ordinal);

    /// <summary>Gets sanity-check anomalies. Anomalies are flagged and still delivered.</summary>
    public IReadOnlyList<string> Anomalies { get; init; } = [];
}
