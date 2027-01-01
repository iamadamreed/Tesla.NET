# Forensic data-model audit

This audit checks Tesla.NET telemetry and Fleet API models against Tesla's official wire contracts. Generated tables live in [data-model-audit-tables.md](data-model-audit-tables.md). Tests in `tests/Tesla.Telemetry.Tests/DataModelAuditTests.cs` fail if the vendored protobufs drift from the pinned hashes or if any `Field`, `Value` oneof, or enum member lacks a generated mapping.

## Sources

| Source | Pin |
| --- | --- |
| [teslamotors/fleet-telemetry](https://github.com/teslamotors/fleet-telemetry) | `fed2634bcbc4003b614195043deefe4858cf8c4d` (2026-12-23). Last proto change: `6689adb831691b1de211b4aa8220babf7309f31c` (`Add SemiCruiseActive field`). |
| Vendored protobufs | `src/Tesla.Telemetry/Protos/*.proto`, SHA-256 hashes in `src/Tesla.Telemetry/Protos/upstream-pin.json`. Byte-identical to the pinned commit. |
| FlatBuffers stream envelope | `messages/tesla/FlatbuffersEnvelope.go`, `FlatbuffersStream.go`, `Message.go`, `messages/stream_message.go` at the same fleet-telemetry commit. Topics: `V`, `alerts`, `errors`, `connectivity`, `metrics`. |
| [teslamotors/vehicle-command](https://github.com/teslamotors/vehicle-command) | `c5bdbc35ed54bd62d68b0db997c189b6fdffbf2f`. Used for Tesla.SS256 JWS audience `TelemetryClient` and proxy rewrite of `fleet_telemetry_config` to `fleet_telemetry_config_jws`. |
| Fleet API docs | [Available Data](https://developer.tesla.com/docs/fleet-api/fleet-telemetry/available-data), [Fleet Telemetry](https://developer.tesla.com/docs/fleet-api/fleet-telemetry), [vehicle endpoints](https://developer.tesla.com/docs/fleet-api/endpoints/vehicle-endpoints), [partner endpoints](https://developer.tesla.com/docs/fleet-api/endpoints/partner-endpoints), [conventions](https://developer.tesla.com/docs/fleet-api/getting-started/conventions), [announcements](https://developer.tesla.com/docs/fleet-api/announcements). Fetched 2027-01-01. |

## Counts checked

| Surface | Count |
| --- | --- |
| `Field` enum values | 281 (`Unknown` = 0 through `SemiCruiseActive` = 280) |
| Streamable fields | 280 |
| `Value` oneof cases | 56 |
| Unused `Value` tags | 20, 56, 58, 59 |
| `vehicle_data.proto` enums | 46 |
| `vehicle_data.proto` messages | 7 (`LocationValue`, `Doors`, `TireLocation`, `Time`, `Value`, `Datum`, `Payload`) |
| Alert / error / connectivity / metric messages and enums | Covered in the generated tables |
| Available Data documented fields | 261 named rows. `ScheduledDepartureTime` is in the proto and omitted from Available Data. Deprecated and experimental proto fields are selectable and catalogued. |

Vendored protobufs matched upstream at audit time. Tesla.NET exposes the generated types directly (`Telemetry.VehicleData.Field`, `Value`, enums, messages). The new `FleetTelemetryFieldCatalog` records documented type, expected typed oneof, units, location-scope, and always-typed status for every field.

## prefer_typed and invalid values

- Available Data: a datum may be `invalid: true` instead of the expected type.
- Through firmware before client 1.1.0, `prefer_typed=false` sent `string_value`. Client 1.1.0 removed `prefer_typed`; vehicles always send typed data. Fields 179+ were always typed.
- `ChargeState` is documented as `string`. Proto `ChargingState` is marked deprecated and unused. `DetailedChargeState` is the typed charge enum.
- `FleetTelemetryValueConverter` preserves the wire oneof, including `string_value` fallback and unknown enum numbers.

## Config builder

JSON names match Tesla: `hostname`, `port`, `ca`, `fields`, `alert_types`, `delivery_policy`, `prefer_typed`, `interval_seconds`, `minimum_delta`, `resend_interval_seconds`, `include_fields`.

Google.Protobuf C# generation rewrites some official names (`DCDCEnable` → `Dcdcenable`, `BMSState` → `Bmsstate`, `ACChargingPower` → `AcchargingPower`). `Field.ToString()` therefore is not a Tesla configuration key. `FleetTelemetryFieldNames` restores the protobuf `OriginalName`.

Fixes in this audit:

- Every non-`Unknown` `Field` is selectable, including deprecated and experimental names.
- Empty `include_fields` is omitted.
- `include_fields` entries must be official field names.
- `MilesSinceReset` and `SelfDrivingMilesSinceReset` may only include each other.
- `SelfDrivingMilesSinceReset` requires `minimum_delta >= 1`.
- Alert types are limited to `customer`, `service`, and `service-fix`.
- Location-scope fields match the Fleet Telemetry overview: `Location`, `OriginLocation`, `DestinationLocation`, `DestinationName`, `RouteLine`, `GpsState`, `GpsHeading`, `GpsAccuracyMeters`.

## Decoder and sink wrapping

`FleetTelemetryRecordParser` already decoded every topic into the generated protobuf messages. Gaps fixed here:

- Sink conversion previously handled only primitive oneofs, `LocationValue`, and `invalid`. Enum and message oneofs (`ShiftState`, `LaneAssistLevel`, `Doors`, `Time`, `TireLocation`, and the rest) fell through to protobuf debug text.
- Alert records dropped audiences and timestamps. Error records dropped body, tags, and created_at. Connectivity dropped `connection_id` and `network_interface`. Metrics dropped every metric name, tag, and value.

## Fleet API REST models on `main`

`main` exposes partner register/public key, vehicle list, telemetry config create/get/delete, and telemetry errors.

| Model | Missing fields found | Fix |
| --- | --- | --- |
| `VehicleSummary` | Known vehicle-list keys `user_id`, `tokens`, `id_s`, `calendar_enabled`, `backseat_token`, `backseat_token_updated_at`, `option_codes` were only in `ExtensionData`. Official docs omit the full schema. | Added typed properties. Extra keys still land in `ExtensionData`. |
| `GranularAccess` | No `ExtensionData`. | Added. |
| `FleetApiEnvelope<T>` | Conventions document `messages` on 422 bodies. | Added `Messages`. |
| Telemetry config GET/create, errors, partner public key | Live wrappers `key_paired`, `fleet_telemetry_errors`, hex `public_key` were already modeled after PR #1. | No further change. |

`GET /api/1/partner_accounts/fleet_telemetry_error_vins` is documented and is not on the `main` client.

## PR #2 (`cursor/readonly-fleet-api-rest-7c0e`) is not merged

PR [#2](https://github.com/iamadamreed/Tesla.NET/pull/2) is open. Its models were audited on that branch and were not copied onto this branch.

PR #2 keeps a small typed subset and stores the rest in `ExtensionData`. That preserves unknown keys, but the typed surface is incomplete versus known `vehicle_data` and related responses:

- `VehicleDataResponse` omits `user_id`, `tokens`, `id_s`, `calendar_enabled`, `option_codes`, `color`, `access_type`, `in_service`, `api_version`, `granular_access`, and blocks such as `speed_limit_mode`, `software_update`, `media_info`, `media_state`.
- `VehicleChargeState` types only `battery_level`, `usable_battery_level`, `charging_state`, `charge_limit_soc`, `charge_energy_added`, `charger_power`, `timestamp`. Known keys such as `battery_range`, `charge_rate`, `charger_voltage`, `charger_actual_current`, `charge_port_door_open`, `charge_port_latch`, `conn_charge_cable`, `fast_charger_present`, `fast_charger_type`, `time_to_full_charge`, and scheduled-charging fields are untyped.
- `VehicleClimateState` omits `driver_temp_setting`, `passenger_temp_setting`, `seat_heater_*`, `fan_status`, defrost flags, and `battery_heater`.
- `VehicleDriveState` omits `power`, `gps_as_of`, native location fields, and active-route fields.
- `VehicleVehicleState` omits `vehicle_name`, window states, TPMS, software update, sentry/valet, and Homelink fields. `sentry_mode` is typed as `bool?` while vehicle_data often returns a string or nested object depending on firmware.
- `VehicleConfig` omits `trim_badging`, `roof_color`, `charge_port_type`, `rhd`, `eu_vehicle`, `sun_roof_installed`, `efficiency_package`.
- `VehicleGuiSettings` omits `gui_24_hour_time` and `gui_tirepressure_units`.
- `UserMeResponse` omits `profile_image_url` siblings Tesla may return; official docs omit the schema.
- Charging history uses `data` / `totalResults` rather than the Fleet envelope. That matches the unofficial shape PR #2 recorded; official charging docs omit the response schema.
- Energy, warranty, options, specs, service history, and nearby-charger models are similarly partial. Official pages document some keys (`batteryCapacityKwh`, service-history visit cost fields) and omit others.

Those PR #2 gaps should be fixed on that branch. This audit did not merge PR #2.

## Envelope notes (VIN extraction is on another branch)

`FleetTelemetryStreamCodec` and `TeslaTelemetryServer` were left unchanged.

Observed envelope differences versus `messages/tesla`:

- Decode reads `sender_id` (slot 6) and `device_id` (slot 12). It does not expose `device_type` (slot 10) or `delivered_at_epoch_ms` (slot 14).
- Official identity prefers `device_type` + `device_id`. `sender_id` is deprecated and typically `vehicle_device.<VIN>` or similar.
- Encode uses `StartObject(6)` for the stream table, matching generated `FlatbuffersStreamStart`.
- VIN extraction from payload vs certificate is on PR #3. Live frames in this sample left protobuf `vin` empty and put the VIN in envelope `DeviceId`.

## Live frame verification

Forty-six frames captured on 2027-01-01 from a Model Y on firmware 2026.44.25, fleet telemetry client 1.3.1, user-agent Hermes/1.16.9, were decoded locally. The frames contain a real VIN and real coordinates, so they are not in this repository. Counts below omit those values. Decoding used the envelope reader from `cursor/telemetry-vin-deviceid-7c0e` (`ed4b318`, PR #3) and Tesla's Go reference `messages.StreamMessageFromBytes` plus `protos.Payload` unmarshal from fleet-telemetry `fed2634bcbc4003b614195043deefe4858cf8c4d`.

| Check | Result |
| --- | --- |
| Frames decoded by Go and by Tesla.NET | 46 / 46, 0 errors |
| Topic | `V` × 46 |
| Envelope `messageType` | FlatbuffersStream (4) × 46 |
| `DeviceType` | `vehicle_device` × 46 |
| `DeviceId` present | 46 / 46 |
| `SenderId` present | 46 / 46 |
| `DeliveredAtEpochMs` | 0 on all 46 (vehicle omitted the field) |
| Protobuf `vin` present | 0 / 46 |
| `is_resend` | false × 46 |
| Datums per frame | 1 × 46 |
| Unknown `Field` numbers | 0 |
| Go vs Tesla.NET field/oneof pairs | identical |

| Field | Count | Wire oneof | Documented type |
| --- | --- | --- | --- |
| `Location` | 25 | `location_value` | Location |
| `VehicleSpeed` | 16 | `double_value` | real |
| `Odometer` | 5 | `double_value` | real |

No string-vs-typed fallback appeared. The capture config did not set `prefer_typed`. Client 1.3.1 always sends typed data, which matches these frames. Recommendation: leave `prefer_typed` unset, or set it true for older firmware; do not expect string values from this client.

This audit branch still does not map envelope `DeviceType` or `DeliveredAtEpochMs`. PR #3 adds those fields. Payload VIN is empty on every live frame, so VIN binding must use envelope `DeviceId`, which PR #3 implements.

JSON Lines previously flattened `Location` to a `"lat,lon"` string. Sink conversion already kept structured latitude/longitude and full `double` precision for `Odometer` and `VehicleSpeed`. JSON Lines now writes numbers as JSON numbers and `Location` as `{ "latitude", "longitude" }`. A synthetic fixture with fake VIN `5YJ3E1EA0KF000001` and coordinates `37.0,-122.0` covers that path.

## Remaining unknowns

- This live sample covers only `Location`, `VehicleSpeed`, and `Odometer`. Other fields were not present in the 46 frames.
- Firmware can change a field's oneof. The converter accepts whichever oneof is present.
- Exact `vehicle_data` JSON types for `sentry_mode`, `shift_state` nullability, and some nested objects vary by firmware. Official Fleet API pages omit full response schemas.
- `RouteLastUpdated` is documented as broken.
- Timestamp fields are documented as incorrectly reporting Pacific Time.
- `ScheduledDepartureTime` has no Available Data row.
- Experimental and deprecated proto fields have no documented type.
- Tractor/trailer park-brake documented type is only "enum"; catalog maps them to `TractorAirStatus` / `TrailerAirStatus` from the proto oneof names. Unverified on a Semi.
- Partner `fleet_telemetry_error_vins` response is documented only as a VIN list.
- Charging invoice is a PDF, not a JSON model.
- Signing a telemetry config against a real vehicle remains untested.
