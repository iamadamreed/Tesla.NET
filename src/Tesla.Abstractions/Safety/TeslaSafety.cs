namespace Tesla.Abstractions.Safety;

/// <summary>
/// Documented safety defaults for Fleet API consumers.
/// </summary>
/// <remarks>
/// Tesla's best practices state that <c>vehicle_data</c> must never be polled regularly and that
/// frequently waking vehicles is a sign of improper application design. Waking a vehicle and
/// calling <c>vehicle_data</c> are billable. Prefer Fleet Telemetry for ongoing data.
/// </remarks>
public static class TeslaSafety
{
    /// <summary>
    /// Human-readable warning that applications must not poll <c>vehicle_data</c>.
    /// </summary>
    public const string VehicleDataPollingWarning =
        "Never poll GET /api/1/vehicles/{vin}/vehicle_data on a timer. Each call is a live, billable request to the vehicle and can keep it awake. Use Fleet Telemetry for ongoing data. Tesla.NET does not expose vehicle_data or wake_up.";

    /// <summary>
    /// Tesla recommends refreshing tokens that expire within this window.
    /// </summary>
    public static readonly TimeSpan TokenRefreshSkew = TimeSpan.FromMinutes(1);
}
