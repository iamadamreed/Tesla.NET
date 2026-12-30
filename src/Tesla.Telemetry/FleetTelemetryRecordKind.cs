namespace Tesla.Telemetry;

/// <summary>
/// Fleet Telemetry record topic / transaction type.
/// </summary>
public enum FleetTelemetryRecordKind
{
    /// <summary>Unknown topic.</summary>
    Unknown = 0,

    /// <summary>Vehicle data payload. Topic <c>V</c>.</summary>
    VehicleData = 1,

    /// <summary>Vehicle alerts. Topic <c>alerts</c>.</summary>
    Alerts = 2,

    /// <summary>Vehicle errors. Topic <c>errors</c>.</summary>
    Errors = 3,

    /// <summary>Connectivity events. Topic <c>connectivity</c>.</summary>
    Connectivity = 4,

    /// <summary>Vehicle metrics. Topic <c>metrics</c>.</summary>
    Metrics = 5,
}
