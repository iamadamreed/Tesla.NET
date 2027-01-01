using System.Text.Json.Serialization;

namespace Tesla.Telemetry.Server;

/// <summary>Source-generated JSON context for sink output.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    Converters = [typeof(JsonLinesRecordConverter)])]
[JsonSerializable(typeof(JsonLinesRecord))]
[JsonSerializable(typeof(RawFrameCaptureRecord))]
[JsonSerializable(typeof(Dictionary<string, object?>))]
[JsonSerializable(typeof(IDictionary<string, object?>))]
internal sealed partial class TelemetryServerJsonContext : JsonSerializerContext;
