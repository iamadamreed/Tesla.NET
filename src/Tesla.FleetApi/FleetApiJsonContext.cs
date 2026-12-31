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
[JsonSerializable(typeof(FleetApiEnvelope<bool>), TypeInfoPropertyName = "FleetApiEnvelopeBoolean")]
[JsonSerializable(typeof(FleetApiErrorBody))]
[JsonSerializable(typeof(PartnerRegisterRequest))]
[JsonSerializable(typeof(FleetTelemetryConfigCreateRequest))]
[JsonSerializable(typeof(FleetTelemetryConfigJwsRequest))]
[JsonSerializable(typeof(VehicleSummary))]
[JsonSerializable(typeof(JsonElement))]
[JsonSerializable(typeof(Dictionary<string, JsonElement>))]
[JsonSerializable(typeof(FleetApiEnvelope<UserMeResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<List<UserOrder>>))]
[JsonSerializable(typeof(FleetApiEnvelope<UserRegionResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<FeatureConfigResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<VehicleDataResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<NearbyChargingSitesResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<ReleaseNotesResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<ServiceDataResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<List<VehicleDriver>>))]
[JsonSerializable(typeof(FleetStatusRequest))]
[JsonSerializable(typeof(FleetApiEnvelope<FleetStatusResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<RecentAlertsResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<ServiceHistoryResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<ServiceVisitDetail>))]
[JsonSerializable(typeof(FleetApiEnvelope<InvitationsResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<DataReportListResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<VehicleSpecsResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<VehicleOptionsResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<WarrantyDetailsResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<EligibleSubscriptionsResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<EligibleUpgradesResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<EnterpriseRolesResponse>))]
[JsonSerializable(typeof(ChargingHistoryEnvelope))]
[JsonSerializable(typeof(FleetApiEnvelope<ChargingSessionsResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<List<EnergyProduct>>))]
[JsonSerializable(typeof(FleetApiEnvelope<EnergySiteInfo>))]
[JsonSerializable(typeof(FleetApiEnvelope<EnergyLiveStatus>))]
[JsonSerializable(typeof(FleetApiEnvelope<EnergySiteStatus>))]
[JsonSerializable(typeof(FleetApiEnvelope<EnergyBackupTimeRemaining>))]
[JsonSerializable(typeof(FleetApiEnvelope<EnergyChargerLiveStatus>))]
[JsonSerializable(typeof(FleetApiEnvelope<EnergyTariffRate>))]
[JsonSerializable(typeof(FleetApiEnvelope<EnergyCalendarHistoryResponse>))]
[JsonSerializable(typeof(FleetApiEnvelope<EnergyTelemetryHistoryResponse>))]
internal sealed partial class FleetApiJsonContext : JsonSerializerContext;
