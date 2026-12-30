using System.Text.Json.Serialization;

namespace Tesla.Telemetry;

/// <summary>
/// JSON context for Fleet Telemetry configuration objects.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(FleetTelemetryConfig))]
[JsonSerializable(typeof(FleetTelemetryFieldOptions))]
[JsonSerializable(typeof(Dictionary<string, FleetTelemetryFieldOptions>))]
internal sealed partial class TelemetryJsonContext : JsonSerializerContext;
