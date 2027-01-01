using System.Text.Json.Serialization;

namespace Tesla.Telemetry.Server;

/// <summary>Source-generated JSON context for sink output.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(JsonLinesRecord))]
[JsonSerializable(typeof(RawFrameCaptureRecord))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(IDictionary<string, string>))]
internal sealed partial class TelemetryServerJsonContext : JsonSerializerContext;
