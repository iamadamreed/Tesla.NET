using System.Text.Json.Serialization;

namespace Tesla.Telemetry;

/// <summary>
/// Per-field Fleet Telemetry streaming options.
/// </summary>
[JsonConverter(typeof(FleetTelemetryFieldOptionsConverter))]
public sealed class FleetTelemetryFieldOptions
{
    /// <summary>
    /// Gets or sets the minimum seconds between publishes of this field. Required by Tesla.
    /// </summary>
    public int IntervalSeconds { get; set; } = 10;

    /// <summary>
    /// Gets or sets the numeric change threshold. Location fields measure delta in meters on telemetry client 1.0.0+.
    /// </summary>
    public double? MinimumDelta { get; set; }

    /// <summary>
    /// Gets or sets the interval at which the field is resent even when unchanged. Requires firmware 2024.44.32+.
    /// </summary>
    public int? ResendIntervalSeconds { get; set; }

    /// <summary>
    /// Gets or sets fields included whenever this parent field is published. Requires telemetry client 1.3.0+.
    /// </summary>
    public IList<string> IncludeFields { get; set; } = [];
}
