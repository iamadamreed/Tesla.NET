namespace Tesla.Telemetry;

/// <summary>
/// Strongly typed Fleet Telemetry configuration signed and sent to a vehicle.
/// </summary>
public sealed class FleetTelemetryConfig
{
    /// <summary>Gets or sets the fleet-telemetry server hostname.</summary>
    public string Hostname { get; set; } = string.Empty;

    /// <summary>Gets or sets the server port. Tesla defaults to 443.</summary>
    public int Port { get; set; } = 443;

    /// <summary>Gets or sets the PEM CA chain for the telemetry server certificate.</summary>
    public string Ca { get; set; } = string.Empty;

    /// <summary>Gets or sets the fields to stream.</summary>
    public IDictionary<string, FleetTelemetryFieldOptions> Fields { get; set; } =
        new Dictionary<string, FleetTelemetryFieldOptions>(StringComparer.Ordinal);

    /// <summary>Gets or sets alert types to stream, for example service or customer.</summary>
    public IList<string> AlertTypes { get; set; } = [];

    /// <summary>
    /// Gets or sets the delivery policy. <c>latest</c> resends un-acked data and requires telemetry server 0.7.1+.
    /// </summary>
    public string? DeliveryPolicy { get; set; }

    /// <summary>
    /// Gets or sets prefer_typed. Vehicles ignore this after August 2025 and always send typed data.
    /// </summary>
    public bool? PreferTyped { get; set; }
}
