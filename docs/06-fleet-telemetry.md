# 06 · Fleet Telemetry

Tesla.NET generates C# types from the official protobufs in [teslamotors/fleet-telemetry/protos](https://github.com/teslamotors/fleet-telemetry/tree/main/protos).

## Configuration builder

`FleetTelemetryConfigBuilder` supports:

- `hostname`, `port`, `ca`
- per-field `interval_seconds`, `minimum_delta`, `resend_interval_seconds`, `include_fields`
- `delivery_policy`
- `prefer_typed` (ignored by vehicles after August 2025; data is always typed)
- `alert_types`

Location fields require the `vehicle_location` scope: `Location`, `OriginLocation`, `DestinationLocation`, `DestinationName`, `RouteLine`, `GpsState`, `GpsHeading`, `GpsAccuracyMeters`.

`FleetTelemetryFieldCatalog` lists every official `Field` with its documented type and expected typed oneof. `FleetTelemetryValueConverter` decodes both typed values and `prefer_typed=false` string fallbacks.

## Signing

Current vehicles require a signed `fleet_telemetry_config`. `FleetTelemetryJwsSigner.SignForFleet` produces a Tesla.SS256 JWS with audience `com.tesla.fleet.TelemetryClient`. Post the token with `IFleetApiClient.CreateFleetTelemetryConfigJwsAsync`.

The Schnorr implementation is a C# port of `teslamotors/vehicle-command` `internal/schnorr`. Unit tests match the official hello-world and RFC 6979 vectors. Signing against a real vehicle is **untested**.

## Record parser

`FleetTelemetryRecordParser` accepts:

- protobuf payloads (fleet-telemetry default)
- proto JSON payloads (`transmit_decoded_records`)

Topics: `V`, `alerts`, `errors`, `connectivity`, `metrics`.

`Tesla.Telemetry.Server` can host the vehicle WebSocket. See [07 · Telemetry Server](07-telemetry-server.md). Tesla's Go server remains a valid alternative; feed its output records to the parser.
