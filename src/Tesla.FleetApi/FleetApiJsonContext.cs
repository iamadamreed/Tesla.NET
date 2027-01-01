using System.Text.Json;
using System.Text.Json.Serialization;
using Tesla.FleetApi.Models;

namespace Tesla.FleetApi;

/// <summary>
/// AOT-safe JSON context for Fleet API request and response contracts.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(FleetApiEnvelope<VehicleSummary>))]
[JsonSerializable(typeof(FleetApiEnvelope<List<VehicleSummary>>))]
[JsonSerializable(typeof(FleetApiEnvelope<PartnerPublicKeyResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<FleetTelemetryConfigCreateResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<FleetTelemetryConfigGetResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<FleetTelemetryErrorsResponse>))]
[JsonSerializable(typeof(FleetTelemetryErrorsResponse))]
[JsonSerializable(typeof(FleetTelemetryError))]
[JsonSerializable(typeof(FleetApiEnvelope<JsonElement>), TypeInfoPropertyName = "FleetApiEnvelopeJsonElement")]
[JsonSerializable(typeof(FleetApiErrorBody))]
[JsonSerializable(typeof(PartnerRegisterRequest))]
[JsonSerializable(typeof(FleetTelemetryConfigCreateRequest))]
[JsonSerializable(typeof(FleetTelemetryConfigJwsRequest))]
[JsonSerializable(typeof(VehicleSummary))]
[JsonSerializable(typeof(JsonElement))]
[JsonSerializable(typeof(Dictionary<string, JsonElement>))]
[JsonSerializable(typeof(IReadOnlyList<string>))]
[JsonSerializable(typeof(IReadOnlyDictionary<string, IReadOnlyList<string>>))]
internal sealed partial class FleetApiJsonContext : JsonSerializerContext;
