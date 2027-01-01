namespace Tesla.Telemetry.Server;

/// <summary>Counts rows written by a JSON Lines import.</summary>
public sealed class TelemetryImportResult
{
    /// <summary>Gets the number of telemetry JSON Lines records inserted.</summary>
    public int RecordsInserted { get; init; }

    /// <summary>Gets the number of telemetry JSON Lines records skipped as duplicates.</summary>
    public int RecordsSkipped { get; init; }

    /// <summary>Gets the number of raw-frame JSON Lines records inserted.</summary>
    public int RawFramesInserted { get; init; }

    /// <summary>Gets the number of raw-frame JSON Lines records skipped as duplicates.</summary>
    public int RawFramesSkipped { get; init; }
}
