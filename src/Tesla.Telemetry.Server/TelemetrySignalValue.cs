namespace Tesla.Telemetry.Server;

/// <summary>Typed columns extracted from one telemetry field value.</summary>
internal readonly struct TelemetrySignalValue
{
    public double? Real { get; init; }

    public long? Integer { get; init; }

    public string? Text { get; init; }

    public bool? Bool { get; init; }

    public double? Latitude { get; init; }

    public double? Longitude { get; init; }

    public string? Json { get; init; }
}
